using System;

namespace SFA.DAS.Recruit.Extensions;

public static class StringExtensions
{
    public static T ToEnum<T>(this string value) where T : Enum
    {
        return (T)Enum.Parse(typeof(T), value);
    }
}