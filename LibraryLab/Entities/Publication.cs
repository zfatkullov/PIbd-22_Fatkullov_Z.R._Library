using LibraryLab.Entities.Enums;

namespace LibraryLab.Entities;

public sealed class Publication : Entity
{
    private Publication() { }

    [System.ComponentModel.DataAnnotations.Required]
    public string Title { get; private set; } = null!;
    [System.ComponentModel.DataAnnotations.Required]
    public string InventoryNumber { get; private set; } = null!;
    public PublicationKind Kind { get; private set; }
    public Subject Subject { get; private set; }

    private Publication(string title, string inventoryNumber, PublicationKind kind, Subject subject, Guid? id) : base(id)
    {
        Title = Validation.Required(title, "Название");
        InventoryNumber = Validation.Required(inventoryNumber, "Инвентарный номер");
        if (!Enum.IsDefined(kind))
            throw new ArgumentException("Выберите вид источника.");
        Kind = kind;
        Subject = Validation.Subjects(subject, true);
    }

    public static Publication Create(string title, string inventoryNumber, PublicationKind kind, Subject subject, Guid? id = null)
    {
        return new Publication(title, inventoryNumber, kind, subject, id);
    }
}
