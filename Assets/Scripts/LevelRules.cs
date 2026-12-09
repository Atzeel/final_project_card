public static class LevelRules
{
    // 每行一关，三列依次是攻击、回血、攻速。
    // H = 红心，S = 蓝星，D = 绿方块。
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
