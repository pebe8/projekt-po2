namespace HotelRoomManager.Model;

/// <summary>The result for one inspected point.</summary>
public class ChecklistItem
{
    public int Id { get; private set; }

    public InspectionCriterion Criterion { get; private set; }

    public bool Passed { get; private set; }

    public ChecklistItem(InspectionCriterion criterion, bool passed)
    {
        Criterion = criterion;
        Passed = passed;
    }
}

/// <summary>The saved result of checking one cleaning: the full checklist, the verdict and the inspector's remarks.</summary>
public class Inspection
{
    private readonly List<ChecklistItem> items = new List<ChecklistItem>();

    public int Id { get; private set; }

    public Inspector Inspector { get; private set; } = null!;

    /// <summary>True when the room passed; false when it was sent back.</summary>
    public bool Approved { get; private set; }

    /// <summary>Why the room was sent back; always present on a rejection.</summary>
    public string? Justification { get; private set; }

    /// <summary>Optional remarks.</summary>
    public string? Notes { get; private set; }

    public DateTime PerformedAt { get; private set; }

    public IReadOnlyCollection<ChecklistItem> Items => items;

    /// <summary>Checks the rules of an inspection and throws when the result cannot be saved.</summary>
    internal Inspection(Inspector inspector, List<ChecklistItem> checklist, bool approved,
        string? justification, string? notes, DateTime performedAt)
    {
        foreach (InspectionCriterion criterion in Enum.GetValues<InspectionCriterion>())
        {
            if (checklist.Count(item => item.Criterion == criterion) != 1)
            {
                throw new BusinessRuleException("The checklist must give a result for every inspection point exactly once.");
            }
        }

        bool allPassed = checklist.All(item => item.Passed);

        if (approved && !allPassed)
        {
            throw new BusinessRuleException("A room can be approved only when every point of the checklist has passed.");
        }

        if (!approved && allPassed)
        {
            throw new BusinessRuleException("To send a room back, mark at least one point of the checklist as failed.");
        }

        if (!approved && string.IsNullOrWhiteSpace(justification))
        {
            throw new BusinessRuleException("A justification is required when a room is sent back for re-cleaning.");
        }

        Inspector = inspector;
        Approved = approved;
        Justification = approved ? null : justification!.Trim();
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        PerformedAt = performedAt;
        items.AddRange(checklist);
    }

    /// <summary>Used only by Entity Framework.</summary>
    private Inspection()
    {
    }

    public List<InspectionCriterion> GetFailedCriteria()
    {
        return items.Where(item => !item.Passed).Select(item => item.Criterion).ToList();
    }
}
