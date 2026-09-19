using System;

public enum LuggageSpecialCondition
{
    None,
    Fragile,
    Heavy,
    Express
}

[Serializable]
public class DeliveryOrder
{
    public int cargoTypeIndex;
    public int quantity;
    public int goalIndex;
    public LuggageSpecialCondition condition;
    public int orderId;
}

public static class LuggageConditionRules
{
    public static string GetDisplayName(LuggageSpecialCondition condition)
    {
        switch (condition)
        {
            case LuggageSpecialCondition.Fragile:
                return "壊れ物";
            case LuggageSpecialCondition.Heavy:
                return "重量物";
            case LuggageSpecialCondition.Express:
                return "特急";
            default:
                return "通常";
        }
    }

    public static string GetDescription(LuggageSpecialCondition condition)
    {
        switch (condition)
        {
            case LuggageSpecialCondition.Fragile:
                return "強い衝撃で報酬減額";
            case LuggageSpecialCondition.Heavy:
                return "運搬中の操作が重くなる";
            case LuggageSpecialCondition.Express:
                return "取得後は時間で報酬減額";
            default:
                return "条件なし";
        }
    }

    public static float GetRewardMultiplier(LuggageSpecialCondition condition)
    {
        switch (condition)
        {
            case LuggageSpecialCondition.Fragile:
                return 1.4f;
            case LuggageSpecialCondition.Heavy:
                return 1.3f;
            case LuggageSpecialCondition.Express:
                return 1.5f;
            default:
                return 1f;
        }
    }
}
