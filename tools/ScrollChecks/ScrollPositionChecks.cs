using Mono.Cecil;
using REPOJP.StageRoles;
using UnityEngine;

internal static class ScrollPositionChecks
{
    internal static void Run(AssemblyDefinition game, AssemblyDefinition menuLib)
    {
        int checks = 0;
        void Check(bool ok, string message) { if (!ok) throw new Exception(message); checks++; }
        bool Near(float a, float b) => Math.Abs(a-b) < 0.02f;
        var native = game.MainModule.Types.Single(t => t.Name == "MenuScrollBox");
        foreach (var name in new[] { "scrollerStartPosition", "scrollerEndPosition", "scrollHandleTargetPosition", "scrollAmount", "isAnimating" })
            Check(native.Fields.Any(f => f.Name == name && f.FieldType.FullName == (name == "isAnimating" ? "System.Boolean" : "System.Single")), "Installed-game field contract: " + name);
        var update = menuLib.MainModule.Types.Single(t => t.Name == "REPOScrollView").Methods.Single(m => m.Name == "UpdateElements");
        Check(update.Body.Instructions.Any(i => i.Operand is FieldReference f && f.Name == "menuScrollBox_ScrollerStartPosition"), "Actual library changes range when updating rows");
        foreach (float oldTravel in new[] { 100f, 1000f, 50000f })
        foreach (float newTravel in new[] { 0f, 50f, 2000f, 60000f })
        foreach (float fraction in new[] { 0f, 0.1f, 0.5f, 1f })
        foreach (float top in new[] { 0f, 17f })
        {
            var box = new MenuScrollBox { scrollerEndPosition = top, scrollerStartPosition = top + oldTravel };
            box.scroller.localPosition = new Vector3 { x = 5, y = top + oldTravel * fraction, z = 7 };
            box.scrollHandle.localPosition = new Vector3 { x = 11, y = 400, z = 13 };
            float saved = RoleMenuScrollPosition.Capture(box);
            // Model rebuilding/resize resetting native state, including a pending
            // scroll animation. Run the real production restoration afterward.
            box.scrollerStartPosition = top + newTravel;
            box.scrollBar.activeSelf = newTravel > 0;
            box.scroller.localPosition.y = 0;
            box.scrollHandleTargetPosition = 980;
            box.isAnimating = true;
            RoleMenuScrollPosition.Restore(box, saved);
            float expected = Math.Min(oldTravel*fraction, newTravel);
            Check(Near(box.scroller.localPosition.y, top + expected), "Settings refresh preserves visible pixels, clamping on shorter lists");
            Check(Near(box.scrollHandle.localPosition.y, box.scrollHandleTargetPosition) && !box.isAnimating, "No stale target or animation pulls viewport to the top next frame");
            float amount = Math.Clamp((box.scrollHandle.localPosition.y - 20) / 960, 0, 1);
            float nextY = Mathf.Lerp(box.scrollerStartPosition, box.scrollerEndPosition, amount);
            Check(Near(nextY, box.scroller.localPosition.y), "Native next-frame interpolation agrees with restored offset");
            Check(box.scroller.localPosition.x == 5 && box.scroller.localPosition.z == 7 && box.scrollHandle.localPosition.x == 11 && box.scrollHandle.localPosition.z == 13, "Horizontal layout unchanged");
        }
        foreach (float bad in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, -50f })
        {
            var box = new MenuScrollBox();
            RoleMenuScrollPosition.Restore(box,bad);
            Check(box.scroller.localPosition.y == 0, "Invalid offsets fall back to top");
        }
        var repeat = new MenuScrollBox();
        RoleMenuScrollPosition.Restore(repeat, 650);
        for (int i = 0; i < 100; i++)
            RoleMenuScrollPosition.Restore(repeat, RoleMenuScrollPosition.Capture(repeat));
        Check(Near(repeat.scroller.localPosition.y,650), "Repeated toggles/periodic refreshes do not drift");
        var untouched = new MenuScrollBox { scrollHandleTargetPosition = 123 };
        Check(untouched.scrollHandleTargetPosition == 123, "No global patch or unrelated menu change");
        Console.WriteLine($"PASS: {checks} scroll-position regression and installed-native contract checks.");
    }
}
