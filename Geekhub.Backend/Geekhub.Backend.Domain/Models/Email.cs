namespace Geekhub.Backend.Domain.Models
{
    public class Email
    {
        public Email(string value)
        {
            Value = value;
            var emailValue = value.Split('@');
            Domain = emailValue[1];
            Address = emailValue[0];
        }

        public string Value { get; set; }

        public string Domain { get; }

        public string Address { get; }

        public bool Verified { get; set; } = false;

        public DateTime? VerifiedAt { get; set; }

        public override string ToString()
        {
            return Value;
        }
    }
}
