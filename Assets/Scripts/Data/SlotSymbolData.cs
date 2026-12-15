using UnityEngine;

namespace UnderpinSlot.Data
{
    /// <summary>
    /// ScriptableObject defining a single slot symbol, its visual sprite,
    /// RNG weight, payout multiplier, and optional bonus triggers.
    /// </summary>
    [CreateAssetMenu(fileName = "Symbol_", menuName = "Underpin Slot/Symbol Data")]
    public class SlotSymbolData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string symbolId = "symbol";
        [SerializeField] private string displayName = "Symbol";
        [SerializeField] private Sprite sprite;
        [SerializeField] private Color accentColor = Color.white;

        [Header("RNG & Payout")]
        [Tooltip("Relative probability weight when sampling this symbol on a reel.")]
        [Min(1)]
        [SerializeField] private int weight = 10;

        [Tooltip("Multiplier applied to the current bet when all 3 reels match this symbol.")]
        [Min(1)]
        [SerializeField] private int threeOfAKindMultiplier = 5;

        [Tooltip("Marks this symbol as the top Jackpot symbol for special fanfare.")]
        [SerializeField] private bool isJackpotSymbol;

        [Header("Bonus")]
        [Tooltip("Number of Free Spins awarded when 3 of this symbol land.")]
        [Min(0)]
        [SerializeField] private int freeSpinsOnWin;

        public string SymbolId => symbolId;
        public string DisplayName => displayName;
        public Sprite Sprite => sprite;
        public Color AccentColor => accentColor;
        public int Weight => weight;
        public int ThreeOfAKindMultiplier => threeOfAKindMultiplier;
        public bool IsJackpotSymbol => isJackpotSymbol;
        public int FreeSpinsOnWin => freeSpinsOnWin;

        /// <summary>
        /// Programmatic initializer used by editor setup tools and unit tests.
        /// </summary>
        public void Configure(
            string id,
            string name,
            Sprite symbolSprite,
            Color color,
            int rngWeight,
            int multiplier,
            bool jackpot = false,
            int freeSpins = 0)
        {
            symbolId = id;
            displayName = name;
            sprite = symbolSprite;
            accentColor = color;
            weight = Mathf.Max(1, rngWeight);
            threeOfAKindMultiplier = Mathf.Max(1, multiplier);
            isJackpotSymbol = jackpot;
            freeSpinsOnWin = Mathf.Max(0, freeSpins);
        }
    }
}
