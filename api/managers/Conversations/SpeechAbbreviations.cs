namespace api.Managers.Conversations;

/// <summary>
/// De indbyggede danske forkortelser til oplæsning (step 57). Hver forkortelse står med de stavemåder, der bruges ("f.eks.", "fx" …).
/// Forkortelser, der også er almindelige ord eller kan betyde flere ting, er ikke med: "man." (mandag) og "fre." ville ødelægge
/// "kan man." i slutningen af en sætning, "mia." og "max" er også navne (de står kun med små bogstaver eller efter et tal), og "s.",
/// "kl.", "min.", "t.", "mio." og "mia." udvides kun ved et tal (<see cref="SpeechNormalizer"/>). Akronymer med store bogstaver (EU, FN,
/// CPR) læses, som de står.
/// </summary>
public static class SpeechAbbreviations
{
    /// <summary>Den indbyggede liste: én række pr. stavemåde, sorteret efter det, der siges.</summary>
    public static IReadOnlyList<SpeechAbbreviation> BuiltIn { get; } =
    [
        .. Forms("med venlig hilsen", "mvh", "m.v.h."),
        .. Forms("venlig hilsen", "vh"),
        .. Forms("kærlig hilsen", "kh"),
        .. Forms("eksempel", "eks.", "eks", "ex.", "ex"),
        .. Forms("for eksempel", "f.eks.", "f.eks", "feks.", "feks", "fx.", "fx", "f.x."),
        .. Forms("blandt andet", "bl.a.", "bl.a"),
        .. Ending("og så videre", "osv.", "osv", "o.s.v."),
        .. Ending("et cetera", "etc.", "etc"),
        .. Ending("med mere", "m.m."),
        .. Ending("med videre", "m.v.", "mv."),
        .. Ending("med flere", "m.fl.", "mfl.", "mfl"),
        .. Ending("og lignende", "o.l."),
        .. Ending("og andre", "o.a."),
        .. Forms("det vil sige", "dvs.", "dvs", "d.v.s."),
        .. Forms("cirka", "ca.", "ca"),
        .. Forms("eventuelt", "evt.", "evt"),
        .. Forms("inklusive", "inkl.", "inkl", "incl."),
        .. Forms("eksklusive", "ekskl.", "ekskl", "excl."),
        .. Forms("på grund af", "pga.", "pga", "p.g.a."),
        .. Forms("vedrørende", "vedr.", "vedr"),
        .. Forms("angående", "ang.", "ang"),
        .. Forms("jævnfør", "jf.", "jf", "jvf.", "jvf"),
        .. Forms("med hensyn til", "mht.", "mht", "m.h.t."),
        .. Forms("i henhold til", "iht.", "iht", "i.h.t."),
        .. Forms("i forhold til", "ift.", "ift", "i.f.t."),
        .. Forms("i forbindelse med", "ifm.", "ifm", "i.f.m."),
        .. Forms("ifølge", "iflg.", "iflg"),
        .. Forms("ved hjælp af", "vha.", "vha", "v.h.a."),
        .. Forms("af hensyn til", "aht.", "a.h.t."),
        .. Forms("henholdsvis", "hhv.", "hhv"),
        .. Forms("sammenlign", "sml.", "sml"),
        .. Forms("versus", "vs.", "vs"),
        .. Forms("på tidspunktet", "p.t.", "pt."),
        .. Forms("dags dato", "d.d."),
        .. Forms("svar udbedes", "s.u."),
        .. Forms("nota bene", "n.b."),
        .. Forms("per", "pr."),
        .. Forms("måned", "md."),
        .. Forms("måneder", "mdr."),
        .. Forms("telefon", "tlf.", "tlf"),
        .. Forms("nummer", "nr.", "nr"),
        .. Forms("punkt", "pkt.", "pkt"),
        .. Forms("stykke", "stk.", "stk"),
        .. Forms("kapitel", "kap."),
        .. Forms("afsnit", "afsn."),
        .. Forms("kvartal", "kvt."),
        .. Forms("århundrede", "årh."),
        .. Forms("procent", "pct.", "pct"),
        .. Forms("kroner", "kr.", "kr"),
        .. Forms("adresse", "adr.", "adr"),
        .. Forms("afdeling", "afd.", "afd"),
        .. Forms("almindelig", "alm.", "alm"),
        .. Forms("diverse", "div.", "div"),
        .. Forms("oprindelig", "opr.", "opr"),
        .. Forms("medlem", "mdl.", "mdl"),
        .. Forms("personer", "pers.", "pers"),
        .. Forms("maksimalt", "maks.", "maks"),
        .. Exact("maksimalt", "max.", "max"),
        .. Forms("gennemsnit", "gns.", "gns", "gnsn."),
        .. Forms("mellem", "ml."),
        .. Forms("tilsvarende", "tilsv."),
        .. Forms("ovenstående", "ovenst.", "ovs."),
        .. Forms("nedenstående", "nedenst."),
        .. Forms("overfor", "ovf."),
        .. Forms("nedenfor", "ndf."),
        .. Forms("forhenværende", "fhv."),
        .. Forms("formand", "fmd."),
        .. Forms("næstformand", "næstfmd."),
        .. Forms("gammel", "gl."),
        .. Forms("herr", "hr."),
        .. Forms("fru", "fr."),
        .. Forms("doktor", "dr."),
        .. Forms("professor", "prof."),
        .. Forms("tur retur", "t/r"),
        .. Forms("c o", "c/o"),
        .. Exact("A S", "A/S"),
        .. Exact("I S", "I/S"),
        .. Exact("P S", "P/S"),
        .. Exact("K S", "K/S")
    ];

    /// <summary>Stavemåder af "eksempel", der også betyder en tidligere kæreste: "min ex" og "hans eks" læses, som de står.</summary>
    public static IReadOnlySet<string> PartnerForms { get; } = new HashSet<string>(StringComparer.Ordinal) { "ex", "eks" };

    /// <summary>Ord, der står foran "ex" og "eks", når de betyder en tidligere kæreste.</summary>
    public static IReadOnlySet<string> PartnerWords { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "min", "din", "sin", "hans", "hendes", "deres", "vores", "jeres", "en", "mors", "fars"
    };

    private static IEnumerable<SpeechAbbreviation> Forms(string expansion, params string[] forms) =>
        forms.Select(x => new SpeechAbbreviation(x, expansion));

    private static IEnumerable<SpeechAbbreviation> Ending(string expansion, params string[] forms) =>
        forms.Select(x => new SpeechAbbreviation(x, expansion, EndsSentence: true));

    private static IEnumerable<SpeechAbbreviation> Exact(string expansion, params string[] forms) =>
        forms.Select(x => new SpeechAbbreviation(x, expansion, CaseSensitive: true));
}
