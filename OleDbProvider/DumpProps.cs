using System;
using System.Runtime.InteropServices;
using ZEverything.OleDb;

internal static class DumpProps
{
    private static readonly Guid Clsid = new Guid("9E175B8B-F52A-11D8-B9A5-505054503030");
    private static readonly Guid DbinitAll = new Guid("c8b522ca-5cf3-11ce-ade5-00aa0044773d");
    private static readonly Guid Dbinit = new Guid("c8b522bc-5cf3-11ce-ade5-00aa0044773d");

    private static void Dump(string label, IntPtr p, int bytes)
    {
        string s = label + ":";
        for (int i = 0; i < bytes; i++) s += Marshal.ReadByte(p, i).ToString("X2");
        Console.WriteLine(s);
    }

    private static void Main()
    {
        Type type = Type.GetTypeFromCLSID(Clsid, true);
        object obj = Activator.CreateInstance(type);
        Console.WriteLine("step: created");
        var props = (IDBProperties)obj;
        Console.WriteLine("step: qi ok");

        IntPtr ids = IntPtr.Zero;
        uint c = 0;
        var set = new DBPROPIDSET { rgPropertyIDs = ids, cPropertyIDs = 0, guidPropertySet = DbinitAll };
        IntPtr sets = Marshal.AllocCoTaskMem(Marshal.SizeOf(typeof(DBPROPIDSET)));
        Marshal.StructureToPtr(set, sets, false);

        uint n = 0;
        IntPtr infoSets = IntPtr.Zero, desc = IntPtr.Zero;
        Console.WriteLine("step: before GetPropertyInfo");
        int hr = props.GetPropertyInfo(1, sets, ref n, out infoSets, out desc);
        Console.WriteLine("step: after GetPropertyInfo");
        Console.WriteLine("INFO hr=0x" + hr.ToString("X8") + " n=" + n);
        if (n > 0 && infoSets != IntPtr.Zero)
        {
            Dump("INFOSET", infoSets, 32);
            IntPtr infos = Marshal.ReadIntPtr(infoSets, 0);
            Dump("INFO0", infos, 48);
            Dump("INFO1", IntPtr.Add(infos, 48), 48);
        }

        uint[] wanted = { 0x0007, 0x003B, 0x003C, 0x00BA, 0x003E, 0x00F8, 0x0040, 0x00A0, 0x20000, 0x10000, 0x000B };
        ids = Marshal.AllocCoTaskMem(wanted.Length * 4);
        for (int i = 0; i < wanted.Length; i++) Marshal.WriteInt32(ids, i * 4, (int)wanted[i]);
        var set2 = new DBPROPIDSET { rgPropertyIDs = ids, cPropertyIDs = (uint)wanted.Length, guidPropertySet = Dbinit };
        Marshal.StructureToPtr(set2, sets, false);

        n = 0;
        IntPtr propSets = IntPtr.Zero;
        hr = props.GetProperties(1, sets, ref n, out propSets);
        Console.WriteLine("PROPS hr=0x" + hr.ToString("X8") + " n=" + n);
        if (n > 0 && propSets != IntPtr.Zero)
        {
            Dump("PROPSET", propSets, 32);
            IntPtr p = Marshal.ReadIntPtr(propSets, 0);
            Dump("PROP0", p, 72);
            Dump("PROP1", IntPtr.Add(p, 72), 72);
        }
    }
}
