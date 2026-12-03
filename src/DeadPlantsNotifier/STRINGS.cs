using STRINGS;
using SanchozzONIMods.Lib;

namespace DeadPlantsNotifier
{
    public class STRINGS
    {
        public static LocString MOD_TITLE = "";
        public static LocString MOD_DESCRIPTION = "";

        public class OPTIONS
        {
            public class DECORATIVE_PLANTS
            {
                public static LocString NAME = "Show a {0} notification for decorative Plants";
            }
        }

        internal static void DoReplacement()
        {
            OPTIONS.DECORATIVE_PLANTS.NAME.ReplaceText("{0}", UI.FormatAsKeyWord(CREATURES.STATUSITEMS.PLANTDEATH.NOTIFICATION.text));
        }
    }
}
