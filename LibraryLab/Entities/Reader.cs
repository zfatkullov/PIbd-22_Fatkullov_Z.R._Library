namespace LibraryLab.Entities;

public sealed class Reader : Entity
{
    private Reader() { }

    [System.ComponentModel.DataAnnotations.Required]
    public string FullName { get; private set; } = null!;
    [System.ComponentModel.DataAnnotations.Required]
    public string CardNumber { get; private set; } = null!;
    public DateTime CardExpiresOn { get; private set; }

    private Reader(string fullName, string cardNumber, DateTime cardExpiresOn, Guid? id) : base(id)
    {
        FullName = Validation.Required(fullName, "ФИО");
        CardNumber = Validation.Required(cardNumber, "Номер билета");
        CardExpiresOn = cardExpiresOn.Date;
    }

    public static Reader Create(string fullName, string cardNumber, DateTime cardExpiresOn, Guid? id = null)
    {
        return new Reader(fullName, cardNumber, cardExpiresOn, id);
    }
}
