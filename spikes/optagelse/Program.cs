using optagelse;

// Optagelses-spike (step 30). Se README.md og RAPPORT.md.
var args2 = new Args(args);
try
{
    switch (args2.Command)
    {
        case "codec":
            Codec.Run(args2);
            break;
        case "browser":
            await BrowserTest.RunAsync(args2);
            break;
        case "oracle":
            Oracle.Run(args2);
            break;
        case "segments":
            Segmentation.Run(args2);
            break;
        default:
            Console.WriteLine("""
                Brug: optagelse <kommando>
                  segments [--clips 20] [--rooms ren,stoej,staerk-stoej,langt-vaek] [--files 1]   (hvad opdelingen i ytringer gør ved talen)
                  codec [model] [--clips 40] [--variants wav,voip-24,...] [--rooms ren,stoej,langt-vaek] [--threads 2] [--tag t]
                  browser [model] [--clips 20] [--rooms ren,stoej,langt-vaek] [--threads 2]
                """);
            return 1;
    }

    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex);
    return 2;
}
