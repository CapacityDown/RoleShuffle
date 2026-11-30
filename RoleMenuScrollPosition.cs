using HarmonyLib;
using System.Reflection;
using UnityEngine;

namespace REPOJP.StageRoles;

// Keep a content offset, not a scrollbar percentage: inserting rows below the
// viewport must not move the row the player is reading. Only Roles calls this.
internal static class RoleMenuScrollPosition
{
    private static readonly FieldInfo Start = AccessTools.Field(typeof(MenuScrollBox), "scrollerStartPosition");
    private static readonly FieldInfo End = AccessTools.Field(typeof(MenuScrollBox), "scrollerEndPosition");
    private static readonly FieldInfo Target = AccessTools.Field(typeof(MenuScrollBox), "scrollHandleTargetPosition");
    private static readonly FieldInfo Amount = AccessTools.Field(typeof(MenuScrollBox), "scrollAmount");
    private static readonly FieldInfo Animating = AccessTools.Field(typeof(MenuScrollBox), "isAnimating");

    internal static float Capture(MenuScrollBox box) => FiniteOffset(box.scroller.localPosition.y - (float)End.GetValue(box)!);

    internal static void Restore(MenuScrollBox box, float offset)
    {
        float end = (float)End.GetValue(box)!;
        float travel = (float)Start.GetValue(box)! - end;
        if (float.IsNaN(travel) || float.IsInfinity(travel) || travel < 0f || !box.scrollBar.activeSelf) travel = 0f;
        offset = Mathf.Clamp(FiniteOffset(offset), 0f, travel);
        float amount = travel > 0f ? 1f - offset / travel : 1f;
        float halfHandle = box.scrollHandle.sizeDelta.y * 0.5f;
        float handleY = Mathf.Lerp(halfHandle, box.scrollBarBackground.rect.height - halfHandle, amount);
        Vector3 handle = box.scrollHandle.localPosition;
        handle.y = handleY;
        box.scrollHandle.localPosition = handle;
        Target.SetValue(box, handleY);
        Amount.SetValue(box, amount);
        Animating.SetValue(box, false);
        Vector3 content = box.scroller.localPosition;
        content.y = end + offset;
        box.scroller.localPosition = content;
    }

    private static float FiniteOffset(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 0f : Mathf.Max(0f, value);
}
