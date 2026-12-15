using System.Collections.Generic;
using System.Linq;
using STRINGS;
using SanchozzONIMods.Lib;

namespace NoManualDelivery
{
    public class STRINGS
    {
        public static LocString MOD_TITLE = "";
        public static LocString MOD_DESCRIPTION = "";

        public const string STAR = "\u2605";
        private const string ALLOWMANUALBUTTON = "{ALLOWMANUALBUTTON}";
        private const string SOLIDTRANSFERARM = "{SOLIDTRANSFERARM}";
        private const string STORAGELOCKER = "{STORAGELOCKER}";

        public static LocString ALLOWMANUALSTORE = "Allow Manual Storage";
        public static LocString ALLOWMANUALPIKUP = "Allow Manual Pickup";
        public static LocString AUTOMATABLE_TOOLTIP = "Allow only if the {SOLIDTRANSFERARM} can't do it in a certain time";

        public class OPTIONS
        {
            public class ALLOWALWAYSPICKUPEDIBLE
            {
                public static LocString NAME = "Duplicants can always pick up Food and Medicine";
                public static LocString TOOLTIP = $"Duplicants will ignore the {ALLOWMANUALBUTTON} checkbox when picking up food and medicine to eat it.";
            }
            public class ALLOWTRANSFERARMPICKUPGASLIQUID
            {
                public static LocString NAME = SOLIDTRANSFERARM + " can pick up and deliver liquid/gas Bottles and Canisters";
                public static LocString TOOLTIP = $"Also adds the {ALLOWMANUALBUTTON} checkbox to the Pitcher Pump, Canister Filler, Bottle Emptier and Canister Emptier.";
            }
            public class HOLDMODE
            {
                public static LocString CATEGORY = $"{STAR} Intellectual mode";
            }
            public class LABEL
            {
                public static LocString NAME = $"Additional the {ALLOWMANUALBUTTON} checkbox mode with {STAR}\nDuplicants will deliver or pick up items to or from these Buildings\nonly if the {SOLIDTRANSFERARM} can't do it in a certain time.";
            }
            public class CHORES
            {
                public static LocString NAME = $"Enable for {UI.FormatAsKeyWord("Supplying")} to Buildings";
            }
            public class CHORESDEFAULT
            {
                public static LocString NAME = "Turn it on for newly built Buildings";
            }
            public class ITEMS
            {
                public static LocString NAME = $"Enable for {UI.FormatAsKeyWord("Pickup")} Items on the floor or from {STORAGELOCKER}-like Buildings";
            }
            public class ITEMSDEFAULT
            {
                public static LocString NAME = "";
            }
            public class TIMEOUT
            {
                public static LocString NAME = "Timeout";
            }
        }

        internal static void DoReplacement()
        {
            var dictionary = new Dictionary<string, string>
            {
                { ALLOWMANUALBUTTON,    UI.UISIDESCREENS.AUTOMATABLE_SIDE_SCREEN.ALLOWMANUALBUTTON },
                { SOLIDTRANSFERARM,     BUILDINGS.PREFABS.SOLIDTRANSFERARM.NAME },
                { STORAGELOCKER,        BUILDINGS.PREFABS.STORAGELOCKER.NAME },
            };
            foreach (var k in dictionary.Keys.ToList())
                dictionary[k] = UI.FormatAsKeyWord(UI.StripLinkFormatting(dictionary[k]));
            Utils.ReplaceAllLocStringTextByDictionary(typeof(STRINGS), dictionary);
            OPTIONS.ITEMSDEFAULT.NAME.ReplaceText(OPTIONS.CHORESDEFAULT.NAME.text);
        }
    }
}
