namespace Colonia.LoginApi.Models
{
    public sealed class RegisterRequest
    {
        public byte RoleId { get; set; } // <- se ignorará en el backend
        public string FirstName { get; set; } = default!;
        public string LastName  { get; set; } = default!;
        public string Email     { get; set; } = default!;
        public string Password  { get; set; } = default!;
        public string? Phone    { get; set; }

        // NUEVO: códigos de registro (opcionales)
        public string? MonitorCode { get; set; }
        public string? CoordinatorCode { get; set; }
    }
}
