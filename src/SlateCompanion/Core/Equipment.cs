namespace SlateCompanion;

/// <summary>Link's pouch in a Breath of the Wild save (PorchItem and its value and equip arrays), read only.</summary>
public static class Equipment
{
    /// <summary>The pouch as the save has it: (index in PorchItem, actor, value, equipped).</summary>
    public static List<(int index, string actor, int value, bool equipped)> Pouch(SaveFile s)
    {
        var raw = s.Get("PorchItem") is { Raw.Length: > 0 } pi ? Convert.FromBase64String(pi.Raw) : [];
        var value = s.Get("PorchItem_Value1")?.Words ?? [];
        var equip = s.Get("PorchItem_EquipFlag")?.Words ?? [];
        var list = new List<(int, string, int, bool)>();
        for (int i = 0; i * 64 + 64 <= raw.Length; i++)
        {
            int end = Array.IndexOf(raw, (byte)0, i * 64, 64);
            var actor = System.Text.Encoding.ASCII.GetString(raw, i * 64, (end < 0 ? i * 64 + 64 : end) - i * 64);
            if (actor.Length == 0) continue;
            list.Add((i, actor, i < value.Length ? unchecked((int)value[i]) : 0, i < equip.Length && equip[i] != 0));
        }
        return list;
    }
}
