namespace GroupSwitch.Business.Scraping.Models
{
    // SubGroupNames is empty when the session concerns the whole promotion.
    public record ParsedSession(
        int Week,
        int Position,
        int DurationInSlots,
        string Title,
        string Teacher,
        string Room,
        string Remark,
        bool IsCancelled,
        IReadOnlyList<string> SubGroupNames
    );
}
