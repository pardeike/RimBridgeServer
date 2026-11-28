using UnityEngine;
using Verse;

namespace RimBridgeFixture;

public sealed class FixtureSettings : ModSettings
{
    public int counter = 1;

    public string label = "default";

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref counter, "counter", 1);
        Scribe_Values.Look(ref label, "label", "default");
    }
}

// The usual mod pattern: the mod keeps the settings object from GetSettings in a field and reads it at run time.
public sealed class FixtureMod : Mod
{
    public static FixtureMod Instance;

    public static FixtureSettings Settings;

    public FixtureMod(ModContentPack content) : base(content)
    {
        Instance = this;
        Settings = GetSettings<FixtureSettings>();
    }

    public override string SettingsCategory() => "RimBridge Live Test Fixture";

    public override void DoSettingsWindowContents(Rect inRect)
    {
        var listing = new Listing_Standard();
        listing.Begin(inRect);
        listing.Label("Counter: " + Settings.counter);
        if (listing.ButtonText("Increase counter", widthPct: 0.5f))
            Settings.counter++;
        // A validated field: at most five characters.
        Settings.label = Widgets.TextField(listing.GetRect(30f), Settings.label, 5);
        listing.End();
    }
}
