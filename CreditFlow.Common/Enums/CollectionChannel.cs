using System.ComponentModel;

namespace CreditFlow.Common.Enums
{
    public enum CollectionChannel
    {
        [Description("Llamada")] 
        Call = 1,
        [Description("WhatsApp")] 
        WhatsApp = 2,
        [Description("Correo")] 
        Email = 3,
        [Description("SMS")]
        SMS = 5,
        [Description("Visita")] 
        Visit = 4
    }
}
