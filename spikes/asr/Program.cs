using asr;

Console.OutputEncoding = System.Text.Encoding.UTF8;
var args2 = new Args(args);
try
{
    switch (args2.Command)
    {
        case "baseline":
            Baseline.Run();
            break;
        case "measure":
            Measure.Run(args2);
            break;
        case "noise":
            NoiseTest.Run(args2);
            break;
        case "lang":
            LangTest.Run(args2);
            break;
        case "timing":
            Timing.Run(args2);
            break;
        case "rescore":
            Rescore.Run();
            break;
        case "report":
            Report.Run();
            break;
        case "makenoise":
            NoiseTest.WriteFiles();
            break;
        case "models":
            foreach (var dir in Directory.Exists(Paths.Models) ? Directory.GetDirectories(Paths.Models) : [])
            {
                var size = Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Sum(x => new FileInfo(x).Length);
                Console.WriteLine($"{Path.GetFileName(dir)}\t{size / 1e6:0} MB");
            }

            break;
        default:
            Console.WriteLine("""
                ASR-spike (step 28). Kør fra løsningens rod: dotnet run --project spikes/asr -- <kommando>

                  baseline                         Gemma-baselinen regnet om på de samme klip
                  measure <model> [--sets fleurs,helle] [--threads 2] [--language da|auto] [--limit n] [--tag t]
                  noise <model> [--language da|auto] [--padclips 4]    Støjtest direkte og efter Silero VAD
                  lang <model> [--clips 5] [--lid]                     Autodetektion mod dansk
                  timing <model> [--threads 2] [--repeat 3]            Ekstra tidsmåling på 5 klip
                  makenoise                        Skriver støjklippene til .data/noise/
                  models                           Viser de hentede modeller
                """);
            break;
    }
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex);
    return 1;
}

return 0;
