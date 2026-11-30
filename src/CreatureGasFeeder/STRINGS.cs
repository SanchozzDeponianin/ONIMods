using SanchozzONIMods.Lib;
using STRINGS;
using static STRINGS.BUILDINGS.PREFABS;

namespace CreatureGasFeeder
{
    public class STRINGS
    {
        public static LocString MOD_TITLE = "";
        public static LocString MOD_DESCRIPTION = "";

        public class BUILDINGS
        {
            public class PREFABS
            {
                public class CREATUREGASFEEDER
                {
                    public static LocString NAME = UI.FormatAsLink("Critter Gaseous Feeder", "CREATUREGASFEEDER");
                    public static LocString DESC = "";
                    public static LocString EFFECT = "";
                }
            }
        }

        internal static void DoReplacement()
        {
            BUILDINGS.PREFABS.CREATUREGASFEEDER.DESC.ReplaceText(CREATUREFEEDER.DESC.text);
            BUILDINGS.PREFABS.CREATUREGASFEEDER.EFFECT.ReplaceText(CREATUREFEEDER.EFFECT.text);
            LocString.CreateLocStringKeys(typeof(BUILDINGS));
        }
    }
}
