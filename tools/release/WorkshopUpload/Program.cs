using System.Text.Json;
using Steamworks;

const uint appId = 2868840;
var item = new PublishedFileId_t(3801483321);
if (args.Length != 4 || args[0] is not ("public" or "public-beta") ||
    args[2] is not ("check" or "upload"))
{
    Console.Error.WriteLine("Usage: WorkshopUpload <branch> <content directory> <check|upload> <change note>");
    return 1;
}

string branch = args[0];
string content = Path.GetFullPath(args[1]);
string[] expected = ["AK_Exusiai.dll", "AK_Exusiai.json", "AK_Exusiai.pck"];
if (!Directory.EnumerateFileSystemEntries(content).Select(Path.GetFileName)
        .Order(StringComparer.Ordinal).SequenceEqual(expected) ||
    expected.Any(file => new FileInfo(Path.Combine(content, file)).Length == 0))
{
    throw new InvalidOperationException("The content directory must contain exactly the three Mod files.");
}

using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(content, "AK_Exusiai.json")));
var mod = manifest.RootElement;
string expectedGameVersion = branch == "public" ? "0.111.1" : "0.114.0";
if (mod.GetProperty("id").GetString() != "AK_Exusiai" ||
    mod.GetProperty("min_game_version").GetString() != expectedGameVersion)
{
    throw new InvalidOperationException($"Wrong package for {branch}.");
}

Console.WriteLine($"Workshop item {item}; branch {branch}; Mod {mod.GetProperty("version").GetString()}; game {expectedGameVersion}");
Environment.SetEnvironmentVariable("SteamAppId", appId.ToString());
Environment.SetEnvironmentVariable("SteamGameId", appId.ToString());
if (SteamAPI.InitEx(out string error) != ESteamAPIInitResult.k_ESteamAPIInitResult_OK)
{
    Console.Error.WriteLine($"Steam initialization failed: {error}");
    return 1;
}

try
{
    var query = SteamUGC.CreateQueryUGCDetailsRequest([item], 1);
    try
    {
        var result = WaitFor<SteamUGCQueryCompleted_t>(SteamUGC.SendQueryUGCRequest(query));
        if (result.m_eResult != EResult.k_EResultOK ||
            !SteamUGC.GetQueryUGCResult(query, 0, out var details) ||
            details.m_eResult != EResult.k_EResultOK || details.m_nConsumerAppID != new AppId_t(appId))
        {
            throw new InvalidOperationException("Could not verify the Slay the Spire 2 Workshop item.");
        }

        if (details.m_ulSteamIDOwner != SteamUser.GetSteamID().m_SteamID)
            throw new InvalidOperationException("The signed-in Steam account is not the item owner.");

        var ranges = new HashSet<(string Min, string Max)>();
        uint count = SteamUGC.GetNumSupportedGameVersions(query, 0);
        for (uint i = 0; i < count; i++)
        {
            if (!SteamUGC.GetSupportedGameVersionData(query, 0, i, out string min, out string max, 256))
                throw new InvalidOperationException("Could not read the item's existing branch ranges.");
            ranges.Add((min, max));
            Console.WriteLine($"Existing range: {min} .. {max}");
        }

        if (!ranges.Contains((branch, branch)))
            throw new InvalidOperationException($"No existing {branch}-only variant found. Upload stopped to protect the other variant.");
    }
    finally
    {
        SteamUGC.ReleaseQueryUGCRequest(query);
    }

    if (args[2] == "check") return 0;

    var update = SteamUGC.StartItemUpdate(new AppId_t(appId), item);
    if (!SteamUGC.SetRequiredGameVersions(update, branch, branch) ||
        !SteamUGC.SetItemContent(update, content))
    {
        throw new InvalidOperationException("Steam rejected the branch range or content directory. Nothing was submitted.");
    }

    var submitted = WaitFor<SubmitItemUpdateResult_t>(SteamUGC.SubmitItemUpdate(update, args[3]));
    if (submitted.m_eResult == EResult.k_EResultTimeout)
    {
        Console.Error.WriteLine("Steam timed out confirming the submission. Check the Workshop change notes before retrying.");
        return 2;
    }
    if (submitted.m_eResult != EResult.k_EResultOK)
        throw new InvalidOperationException($"Workshop submission failed: {submitted.m_eResult}");
    Console.WriteLine($"Steam accepted the {branch} submission for item {item}. Check Workshop review status separately.");
    return 0;
}
finally
{
    SteamAPI.Shutdown();
}

static T WaitFor<T>(SteamAPICall_t call) where T : struct
{
    T result = default;
    bool done = false;
    bool failed = false;
    using var callback = CallResult<T>.Create((value, ioFailure) =>
    {
        result = value;
        failed = ioFailure;
        done = true;
    });
    callback.Set(call);
    var timer = System.Diagnostics.Stopwatch.StartNew();
    while (!done && timer.Elapsed < TimeSpan.FromMinutes(10))
    {
        SteamAPI.RunCallbacks();
        Thread.Sleep(50);
    }
    if (!done || failed)
        throw new InvalidOperationException("Steam returned no confirmed result. Check the Workshop before retrying.");
    return result;
}
