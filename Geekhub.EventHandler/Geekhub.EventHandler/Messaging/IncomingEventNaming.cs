using Geekhub.EventHandler.Domain.Events;
using Wolverine.Util;

namespace Geekhub.EventHandler.Messaging;

public class IncomingEventNaming : IMessageTypeNaming
{
    public bool TryDetermineName(Type messageType, out string messageTypeName)
    {
        if (messageType == typeof(AccountCreatedEvent))
        {
            messageTypeName = "Geekhub.Backend.Domain.Events.AccountCreatedEvent";
            return true;
        }

        if (messageType == typeof(EmailChangedEvent))
        {
            messageTypeName = "Geekhub.Backend.Domain.Events.EmailChangedEvent";
            return true;
        }

        if (messageType == typeof(PasswordResetRequestedEvent))
        {
            messageTypeName = "Geekhub.Backend.Domain.Events.PasswordResetRequestedEvent";
            return true;
        }

        messageTypeName = string.Empty;
        return false;
    }
}
