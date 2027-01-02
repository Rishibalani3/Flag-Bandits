namespace FlagBandits.Economy
{
    /// <summary>
    /// The items a player wears, as the network numbers of the items. 0 = nothing. All four fit into one
    /// synced int.
    /// </summary>
    public struct CosmeticLoadout
    {
        public byte Hat;
        public byte Wrap;
        public byte Effect;
        public byte Badge;

        public int ToCode()
        {
            return Hat | (Wrap << 8) | (Effect << 16) | (Badge << 24);
        }

        public static CosmeticLoadout FromCode(int code)
        {
            return new CosmeticLoadout
            {
                Hat = (byte)code,
                Wrap = (byte)(code >> 8),
                Effect = (byte)(code >> 16),
                Badge = (byte)(code >> 24)
            };
        }

        public void Set(CosmeticSlot slot, int networkId)
        {
            byte value = networkId > 0 && networkId <= byte.MaxValue ? (byte)networkId : (byte)0;
            switch (slot)
            {
                case CosmeticSlot.Hat: Hat = value; break;
                case CosmeticSlot.Wrap: Wrap = value; break;
                case CosmeticSlot.CaptureEffect: Effect = value; break;
                case CosmeticSlot.Badge: Badge = value; break;
            }
        }
    }
}
