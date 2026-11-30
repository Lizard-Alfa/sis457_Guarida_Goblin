using System.ComponentModel.DataAnnotations;

namespace WebGuarida.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "El usuario es obligatorio")]
        public string usuario { get; set; }

        [Required(ErrorMessage = "La contraseña es obligatoria")]
        [DataType(DataType.Password)]
        public string clave { get; set; }

        public bool recordarme { get; set; }
    }
}
