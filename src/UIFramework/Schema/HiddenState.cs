using System;
using System.Collections.Generic;
using System.Linq;

namespace UIFramework;

/// <summary>
/// Whether a field is hidden. A condition (<c>showWhen</c>, the field's own or its section's) switches the same state as
/// the customise mode's Hide and Show do. What the user chose by hand counts while the condition says otherwise; once it says
/// the same with the saved values, the choice is over, and the condition switches the field from there.
/// </summary>
internal static class HiddenState
{
    /// <summary>Tells <paramref name="apply"/> whether the field is hidden and whether its condition hides it, now and
    /// with every change of either.</summary>
    public static void Follow(PageContext ctx, Setting setting, string condition, Action<bool, bool> apply)
    {
        SchemaPage.KnowChoices(ctx);
        bool away = false;
        void Apply() => apply(setting.ByHand ?? away, away);
        ctx.AfterBuild.Add(() => Requirement.Wire(ctx.Fields, ctx.Parts, condition, on =>
        {
            away = !on;
            Apply();
        }));
        if (setting.ByHand == null)
            return;
        ctx.Parts.ByHand.Add(() =>
        {
            if (setting.ByHand != away || !Certain(ctx, condition))
                return false;
            ctx.Layout.SetField(setting.Key, away ? "hidden" : "shown", null);
            setting.ByHand = null;
            Apply();
            return true;
        });
    }

    // Actions count as enabled until Streamer.bot has told: a condition that turns on one is not certain before. It is where
    // another part of it does not hold.
    private static bool Certain(PageContext ctx, string condition)
    {
        List<Requirement.Part> known = Requirement.Parse(condition), actions = known.Where(p => Requirement.ActionOf(p.Key) != null).ToList();
        return actions.Count == 0 || ctx.Parts.Actions?.Known == true || known.Except(actions).Any(p => !Requirement.Holds(ctx.Fields, ctx.Parts, p));
    }

    /// <summary>Writes the user's Hide or Show into the layout: nothing where the field is that way without them.</summary>
    public static void Set(LayoutFile layout, string key, bool hide, bool hiddenByProject, bool hiddenByCondition)
    {
        layout.SetField(key, "hidden", hide && hiddenByCondition ? null : Customize.HiddenOverride(hide, hiddenByProject));
        layout.SetField(key, "shown", !hide && hiddenByCondition ? true : null);
    }

    /// <summary>Takes the choices that are over out of the layout, to be called while the window has the saved values.
    /// True where there were any: the file is not written here.</summary>
    public static bool Settle(WindowParts parts) => parts.ByHand.Count(over => over()) > 0;
}
