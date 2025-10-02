// auth.js - Lógica de autenticación
const API_PORTS = [51791, 7000, 5183, 7183, 5000, 5001];
let API_BASE = null;

// Configuración global
const config = {
    API_PORTS,
    API_BASE
};

// Utilidades
function setMessage(msgDiv, text, type = 'hint') {
    if (!msgDiv) return;
    msgDiv.textContent = text;
    msgDiv.className = type;
    msgDiv.style.display = text ? 'block' : 'none';
}

function setConnectionStatus(connectionStatus, message, isOk = false) {
    if (!connectionStatus) return;
    connectionStatus.textContent = message;
    connectionStatus.className = `connection-status ${isOk ? 'connection-ok' : 'connection-error'}`;
}

function setLoading(submitBtn, loading) {
    if (!submitBtn) return;
    submitBtn.disabled = loading;
    submitBtn.textContent = loading ? 'Ingresando...' : 'Ingresar';
}

// Detección de API
async function testApiConnection(baseUrl) {
    try {
        const response = await fetch(`${baseUrl}/health`, {
            method: 'GET',
            mode: 'cors',
            headers: { 'Accept': 'application/json' }
        });
        return response.ok;
    } catch (error) {
        return false;
    }
}

async function findApiBase() {
    const hostname = window.location.hostname;

    for (const port of API_PORTS) {
        const baseUrl = `https://${hostname}:${port}`;
        const isConnected = await testApiConnection(baseUrl);
        if (isConnected) {
            console.log(`✅ Conectado a: ${baseUrl}`);
            return baseUrl;
        }
    }

    for (const port of API_PORTS) {
        const baseUrl = `http://${hostname}:${port}`;
        const isConnected = await testApiConnection(baseUrl);
        if (isConnected) {
            console.log(`✅ Conectado a: ${baseUrl}`);
            return baseUrl;
        }
    }

    return null;
}

// Login
async function handleLogin(formData, API_BASE, setMessage, setLoading, msgDiv, submitBtn) {
    if (!API_BASE) {
        setMessage(msgDiv, '❌ No se pudo conectar con el servidor', 'error');
        return null;
    }

    setLoading(submitBtn, true);
    setMessage(msgDiv, 'Conectando...', 'hint');

    try {
        const response = await fetch(`${API_BASE}/auth/login`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(formData)
        });

        const responseText = await response.text();
        let responseData;

        try {
            responseData = JSON.parse(responseText);
        } catch (parseError) {
            responseData = { message: responseText };
        }

        if (!response.ok) {
            let errorMessage = 'Error desconocido';
            if (response.status === 401) errorMessage = '❌ Contraseña incorrecta';
            else if (response.status === 403) errorMessage = responseData.message || '❌ Claves inválidas o email no verificado';
            else if (response.status === 404) errorMessage = '❌ Email no registrado';
            else errorMessage = responseData.message || `❌ Error del servidor (${response.status})`;

            setMessage(msgDiv, errorMessage, 'error');
            return null;
        }

        // ✅ LOGIN EXITOSO
        if (responseData.token) {
            setMessage(msgDiv, '✅ ¡Login exitoso! Redirigiendo...', 'ok');
            return responseData;
        } else {
            setMessage(msgDiv, '❌ Error: No se recibió token', 'error');
            return null;
        }

    } catch (error) {
        setMessage(msgDiv, `❌ Error de conexión: ${error.message}`, 'error');
        return null;
    } finally {
        setLoading(submitBtn, false);
    }
}

// Redirección
function redirectByRole(role) {
    const roleNumber = parseInt(role);
    console.log(`🔄 Redirigiendo por rol: ${roleNumber}`);

    switch (roleNumber) {
        case 1: // PADRE
            window.location.href = 'parent-dashboard.html';
            break;
        case 2: // MONITOR
            window.location.href = 'monitor-dashboard.html';
            break;
        case 3: // COORDINADOR
            window.location.href = 'coordinador-dashboard.html';  // ✅ EN ESPAÑOL
            break;
        default:
            window.location.href = 'monitor-dashboard.html';
    }
}



// Inicialización
async function initializeAuth(connectionStatus, setConnectionStatus) {
    console.log('🔍 Buscando servidor API...');
    setConnectionStatus(connectionStatus, '🔍 Buscando servidor API...', false);

    API_BASE = await findApiBase();
    config.API_BASE = API_BASE;

    if (API_BASE) {
        setConnectionStatus(connectionStatus, '✅ Conectado al servidor. Puedes iniciar sesión.', true);
    } else {
        setConnectionStatus(connectionStatus, '❌ No se pudo conectar con el servidor. Verifica que la API esté ejecutándose.', false);
    }

    return API_BASE;
}

// Exportar para usar en otros archivos
window.authModule = {
    config,
    setMessage,
    setConnectionStatus,
    setLoading,
    handleLogin,
    redirectByRole,
    initializeAuth
};