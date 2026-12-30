using CursorCore;

// WPF DrawingVisual / RenderTargetBitmap requires STA thread
var thread = new Thread(() =>
{
    var root = CursorPackCatalog.FindWorkspaceRoot(Environment.CurrentDirectory);
    Console.WriteLine($"Workspace root: {root}");
    var sw = System.Diagnostics.Stopwatch.StartNew();
    void Log(string msg) => Console.WriteLine($"[{sw.Elapsed:mm\\:ss}] {msg}");

    var masterLight = BubblyGenerator.GenerateAll(root, Log);
    DesignerPacksGenerator.GenerateAllNewFamilies(root, masterLight, Log);

    var all = CursorPackCatalog.DiscoverAllPacks(root);
    Log($"Finished generating all families in {sw.Elapsed.TotalSeconds:F1}s! Total discovered packs: {all.Count}");
});
thread.SetApartmentState(ApartmentState.STA);
thread.Start();
thread.Join();
Environment.Exit(0);
