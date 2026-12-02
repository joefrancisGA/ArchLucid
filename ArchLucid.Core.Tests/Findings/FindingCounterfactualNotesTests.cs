using ArchLucid.Core.Findings;

namespace ArchLucid.Core.Tests.Findings;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class FindingCounterfactualNotesTests
{
    [Fact]
    public void Empty_counterfactual_note_does_not_hide_first_usable_sentence()
    {
        string[] notes =
        [
            "unrelated: review complete",
            "counterfactual:  ",
            "COUNTERFACTUAL:  A smaller batch would finish sooner.  ",
            "counterfactual: Second usable sentence.",
        ];

        Assert.Equal("A smaller batch would finish sooner.", FindingCounterfactualNotes.TryParseSentence(notes));
        Assert.Equal("counterfactual:A smaller batch would finish sooner.",
            FindingCounterfactualNotes.ToPrefixedWireValue(notes));
    }

    [Fact]
    public void Empty_or_unrelated_notes_do_not_create_counterfactual_text()
    {
        string[] notes = ["unrelated: review complete", "counterfactual:", "COUNTERFACTUAL: "];

        Assert.Null(FindingCounterfactualNotes.TryParseSentence(notes));
        Assert.Null(FindingCounterfactualNotes.ToPrefixedWireValue(notes));
        Assert.Null(FindingCounterfactualNotes.ToPrefixedWireValue(null));
    }
}
