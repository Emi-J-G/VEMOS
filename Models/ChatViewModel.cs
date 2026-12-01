namespace VEMOS.Models;

public class ChatViewModel
{
    public List<ConversacionChatViewModel> Conversaciones { get; set; } = new List<ConversacionChatViewModel>();
    public List<MensajeChatViewModel> Mensajes { get; set; } = new List<MensajeChatViewModel>();
    public int ConversacionActiva { get; set; }
    public string UsuarioActual { get; set; } = string.Empty;
    public bool HayConversacionSeleccionada { get; set; }
    public string NombreOtroUsuario { get; set; } = string.Empty;
    public string InicialOtroUsuario { get; set; } = "U";
    public string UsernameOtroUsuario { get; set; } = string.Empty;
}
