using System;
using System.Buffers.Binary;

namespace PKHeX.Core;

/// <summary>Save data for Pokémon Luminescent Platinum.</summary>
public sealed class SAV8BSLuminescent : SAV8BS
{
    /// <summary>
    /// Revision bit Luminescent 2.x sets when it writes its packed national Pokédex
    /// (<c>0xFFFF0000 | 0x0100 | 0x34</c>). Luminescent 1.x stamps <c>0xFFFF0000</c> and keeps
    /// BDSP's own 493-entry Pokédex; the game's loader picks the layout by this bit alone.
    /// </summary>
    private const uint NationalDexRevisionBit = 0x0100;

    public SAV8BSLuminescent() : this(new byte[SaveUtil.SIZE_G8BDSP_3], false)
        => SaveRevision = unchecked((int)0xFFFF0134);

    public SAV8BSLuminescent(Memory<byte> data, bool exportable = true) : base(data, exportable)
        => LumiZukan = new(this, data.Slice(0x7A328, 0x30B8));

    /// <summary>The 2.x packed Pokédex. Only meaningful when <see cref="HasNationalDex"/>.</summary>
    public Zukan8bLumi LumiZukan { get; } = null!;

    public override PB8LUMI BlankPKM => new();
    public override Type PKMType => typeof(PB8LUMI);
    public override EntityContext Context => EntityContext.Gen8bLumi;
    public override PersonalTable8BDSP Personal => PersonalTable.BDSPLUMI;
    public override ushort MaxSpeciesID => Legal.MaxSpeciesID_9;
    public override int MaxItemID => 1836;

    public bool IsLuminescentRevision => (BinaryPrimitives.ReadUInt32LittleEndian(Data) & 0xFFFF0000) == 0xFFFF0000;

    /// <summary>True for a Luminescent 2.x save (packed national Pokédex), false for 1.x (BDSP's Pokédex).</summary>
    public bool HasNationalDex => (BinaryPrimitives.ReadUInt32LittleEndian(Data) & NationalDexRevisionBit) != 0;

    protected override SAV8BSLuminescent CloneInternal() => new(Data.ToArray());
    protected override PB8LUMI GetPKM(Memory<byte> data) => new(data);

    // Luminescent's stored hash is not retail BDSP's MD5. Recomputing the retail
    // hash changes an otherwise untouched save, so leave the mod-owned checksum
    // bytes intact until its algorithm has been independently verified.
    protected override void SetChecksums() { }

    protected override void SetDex(PKM pk)
    {
        if (HasNationalDex) LumiZukan.SetDex(pk);
        else base.SetDex(pk); // BDSP's Pokédex skips species past 493 itself
    }

    public override bool GetSeen(ushort species) => HasNationalDex
        ? LumiZukan.GetSeen(species)
        : species <= Legal.MaxSpeciesID_4 && base.GetSeen(species);

    public override bool GetCaught(ushort species) => HasNationalDex
        ? LumiZukan.GetCaught(species)
        : species <= Legal.MaxSpeciesID_4 && base.GetCaught(species);

    /// <summary>Sets one Pokédex entry in whichever layout this save uses; a 1.x save has no entry past 493.</summary>
    public void SetDexEntry(ushort species, bool seen, bool caught)
    {
        if (HasNationalDex)
        {
            LumiZukan.SetEntry(species, seen, caught);
            return;
        }
        if (species is 0 or > Legal.MaxSpeciesID_4) return;
        Zukan.SetState(species, caught ? ZukanState8b.Caught : seen ? ZukanState8b.Seen : ZukanState8b.None);
    }
}
