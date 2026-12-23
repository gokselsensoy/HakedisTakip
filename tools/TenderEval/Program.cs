using TenderEval;

// uret <klasör>                 örnek ihaleyi (datasets/ihale) yeniden üretir
// olc <etiketler.json> <klasör> okuyucuyu klasördeki gerçek belgelerle ölçer
Console.OutputEncoding = System.Text.Encoding.UTF8;
switch (args)
{
    case ["uret", var directory]: SyntheticTender.Write(directory); break;
    case ["olc", var labels, var directory]: Evaluation.Run(labels, directory); break;
    default: Console.WriteLine("Kullanım: uret <klasör> | olc <etiketler.json> <klasör>"); return 1;
}
return 0;
