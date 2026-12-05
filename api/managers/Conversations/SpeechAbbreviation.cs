namespace api.Managers.Conversations;

/// <summary>
/// En forkortelse og det, der siges i stedet (step 57). <c>Abbreviation</c> er stavet, som den står i teksten ("f.eks.", "mvh"), og
/// <c>Expansion</c> er ordene. <c>EndsSentence</c>: forkortelsen slutter ofte en sætning ("osv."), så punktummet bliver, når der kommer
/// et stort bogstav efter. <c>CaseSensitive</c>: forkortelsen passer kun med præcis de store og små bogstaver (brugerens egne med kun store
/// bogstaver, step 58).
/// </summary>
public sealed record SpeechAbbreviation(string Abbreviation, string Expansion, bool EndsSentence = false, bool CaseSensitive = false);
