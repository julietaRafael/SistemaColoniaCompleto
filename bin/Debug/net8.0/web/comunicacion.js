// comunicacion.js - Gestión de comunicación con padres
class ComunicacionManager {
    constructor() {
        this.comunicados = JSON.parse(localStorage.getItem('comunicados')) || [];
        this.init();
    }

    init() {
        this.cargarDestinatarios();
        this.cargarHistorial();
    }

    cargarDestinatarios() {
        // Datos de ejemplo - en una app real vendrían de la API
        const grupos = [
            { id: 1, nombre: 'Grupo 1 - 6-8 años', monitores: ['Carlos Gómez'] },
            { id: 2, nombre: 'Grupo 2 - 9-11 años', monitores: ['Ana López'] },
            { id: 3, nombre: 'Grupo 3 - 12-14 años', monitores: ['Pedro Martínez'] }
        ];

        const selectGrupos = document.getElementById('selectGrupo');
        if (selectGrupos) {
            selectGrupos.innerHTML = '<option value="">Seleccionar grupo...</option>';
            grupos.forEach(grupo => {
                selectGrupos.innerHTML += `<option value="${grupo.id}">${grupo.nombre}</option>`;
            });
        }
    }

    mostrarOpcionesGrupo() {
        const destinatarios = document.getElementById('destinatarios').value;
        const grupoContainer = document.getElementById('grupoContainer');

        if (grupoContainer) {
            grupoContainer.style.display = destinatarios === 'grupo' ? 'block' : 'none';
        }
    }

    enviarComunicado() {
        const destinatarios = document.getElementById('destinatarios').value;
        const grupoId = document.getElementById('selectGrupo').value;
        const asunto = document.getElementById('asuntoComunicado').value;
        const mensaje = document.getElementById('mensajeComunicado').value;
        const urgencia = document.getElementById('urgencia').value;

        if (!asunto || !mensaje) {
            this.mostrarAlerta('❌ Por favor completa todos los campos obligatorios', 'error');
            return;
        }

        if (destinatarios === 'grupo' && !grupoId) {
            this.mostrarAlerta('❌ Por favor selecciona un grupo', 'error');
            return;
        }

        const comunicado = {
            id: Date.now(),
            fecha: new Date().toLocaleString('es-ES'),
            destinatarios: destinatarios,
            grupoId: grupoId,
            asunto: asunto,
            mensaje: mensaje,
            urgencia: urgencia,
            estado: 'enviado',
            destinatariosCount: this.obtenerCantidadDestinatarios(destinatarios, grupoId)
        };

        this.comunicados.unshift(comunicado);
        this.guardarComunicados();
        this.mostrarAlerta('✅ Comunicado enviado exitosamente', 'success');
        this.limpiarFormulario();
        this.cargarHistorial();

        // Simular envío de notificaciones
        this.simularEnvioNotificaciones(comunicado);
    }

    obtenerCantidadDestinatarios(destinatarios, grupoId) {
        const conteos = {
            'todos': 45,
            'grupo': grupoId === '1' ? 15 : grupoId === '2' ? 18 : 12,
            'pendientes': 8
        };
        return conteos[destinatarios] || 0;
    }

    simularEnvioNotificaciones(comunicado) {
        console.log(`📤 Enviando notificaciones a ${comunicado.destinatariosCount} padres:`);
        console.log(`📝 Asunto: ${comunicado.asunto}`);
        console.log(`⏰ Fecha: ${comunicado.fecha}`);
        console.log(`🚨 Urgencia: ${comunicado.urgencia}`);

        // En una app real, aquí se llamaría a la API para enviar emails/notificaciones push
        setTimeout(() => {
            console.log('✅ Notificaciones enviadas exitosamente');
        }, 2000);
    }

    cargarHistorial() {
        const tbody = document.getElementById('historialBody');
        if (!tbody) return;

        tbody.innerHTML = '';

        this.comunicados.forEach(comunicado => {
            const fila = document.createElement('tr');
            fila.innerHTML = `
                <td>${comunicado.fecha}</td>
                <td>${this.obtenerTipoDestinatarios(comunicado.destinatarios, comunicado.grupoId)}</td>
                <td>${comunicado.asunto}</td>
                <td><span class="badge ${this.obtenerClaseUrgencia(comunicado.urgencia)}">${comunicado.urgencia}</span></td>
                <td>${comunicado.destinatariosCount} padres</td>
                <td>
                    <button class="btn-ver" onclick="comunicacionManager.verComunicado(${comunicado.id})">👁️ Ver</button>
                    <button class="btn-reenviar" onclick="comunicacionManager.reenviarComunicado(${comunicado.id})">🔄 Reenviar</button>
                </td>
            `;
            tbody.appendChild(fila);
        });
    }

    obtenerTipoDestinatarios(destinatarios, grupoId) {
        const tipos = {
            'todos': '👨‍👩‍👧‍👦 Todos los padres',
            'grupo': `👥 Grupo ${grupoId}`,
            'pendientes': '⏳ Autorizaciones pendientes'
        };
        return tipos[destinatarios] || destinatarios;
    }

    obtenerClaseUrgencia(urgencia) {
        const clases = {
            'baja': 'badge-success',
            'media': 'badge-warning',
            'alta': 'badge-danger'
        };
        return clases[urgencia] || 'badge-secondary';
    }

    verComunicado(id) {
        const comunicado = this.comunicados.find(c => c.id === id);
        if (comunicado) {
            const modal = `
                <div class="modal" style="display: flex;">
                    <div class="modal-content">
                        <div class="modal-header">
                            <h3>📋 Detalles del Comunicado</h3>
                            <button class="close-modal" onclick="this.parentElement.parentElement.parentElement.style.display='none'">×</button>
                        </div>
                        <div class="form-group">
                            <label><strong>Fecha:</strong></label>
                            <p>${comunicado.fecha}</p>
                        </div>
                        <div class="form-group">
                            <label><strong>Destinatarios:</strong></label>
                            <p>${this.obtenerTipoDestinatarios(comunicado.destinatarios, comunicado.grupoId)}</p>
                        </div>
                        <div class="form-group">
                            <label><strong>Asunto:</strong></label>
                            <p>${comunicado.asunto}</p>
                        </div>
                        <div class="form-group">
                            <label><strong>Mensaje:</strong></label>
                            <div style="background: #f8f9fa; padding: 15px; border-radius: 5px; border-left: 4px solid var(--primary);">
                                ${comunicado.mensaje}
                            </div>
                        </div>
                        <div class="form-group">
                            <label><strong>Urgencia:</strong></label>
                            <span class="badge ${this.obtenerClaseUrgencia(comunicado.urgencia)}">${comunicado.urgencia}</span>
                        </div>
                        <button class="btn btn-secondary" onclick="this.parentElement.parentElement.parentElement.style.display='none'">Cerrar</button>
                    </div>
                </div>
            `;
            document.body.insertAdjacentHTML('beforeend', modal);
        }
    }

    reenviarComunicado(id) {
        const comunicado = this.comunicados.find(c => c.id === id);
        if (comunicado && confirm('¿Estás seguro de que quieres reenviar este comunicado?')) {
            comunicado.fecha = new Date().toLocaleString('es-ES');
            this.guardarComunicados();
            this.mostrarAlerta('✅ Comunicado reenviado exitosamente', 'success');
            this.cargarHistorial();
        }
    }

    limpiarFormulario() {
        document.getElementById('asuntoComunicado').value = '';
        document.getElementById('mensajeComunicado').value = '';
        document.getElementById('urgencia').value = 'media';
        document.getElementById('destinatarios').value = 'todos';
        this.mostrarOpcionesGrupo();
    }

    mostrarAlerta(mensaje, tipo) {
        const alerta = document.createElement('div');
        alerta.style.cssText = `
            position: fixed;
            top: 20px;
            right: 20px;
            padding: 15px 20px;
            border-radius: 5px;
            color: white;
            z-index: 10000;
            font-weight: bold;
            ${tipo === 'success' ? 'background: var(--secondary);' : 'background: var(--danger);'}
        `;
        alerta.textContent = mensaje;
        document.body.appendChild(alerta);

        setTimeout(() => {
            alerta.remove();
        }, 3000);
    }

    guardarComunicados() {
        localStorage.setItem('comunicados', JSON.stringify(this.comunicados));
    }

    // Funciones de pestañas
    // FUNCIÓN CORREGIDA
    openTab(tabName, clickedElement) {
        document.querySelectorAll('.tab-content').forEach(tab => {
            tab.style.display = 'none';
        });
        document.querySelectorAll('.tab-btn').forEach(btn => {
            btn.style.borderBottom = 'none';
        });

        document.getElementById(tabName).style.display = 'block';
        clickedElement.style.borderBottom = '3px solid var(--primary)'; // ✅ Usamos el parámetro
    }
}

// Inicializar cuando se cargue el DOM
document.addEventListener('DOMContentLoaded', function () {
    window.comunicacionManager = new ComunicacionManager();
});