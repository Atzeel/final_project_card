public static class LevelRules
{
    // H=pink，S=blue，D=green。
    private static readonly string[,] recipes =
    {
        { "HSD",   "HHH",   "SSS"   },
        { "DHS",   "DSH",   "DDH"   },
        { "HSDH",  "DHDS",  "SDSH"  },
        { "DSSD",  "HHHH",  "SDSD"  },
        { "HSDHS", "DHSHD", "SDSHD" },
        { "DHSDD", "HHHHH", "SHDSD" }
    };

    public static string GetRecipe(int levelIndex, int rewardIndex)
    {
        return recipes[levelIndex, rewardIndex];
    }
}
