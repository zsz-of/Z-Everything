using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace ZEverything.OleDb
{
    internal static class Ids
    {
        public const string SearchProvider = "9E175B8B-F52A-11D8-B9A5-505054503030";
        public const string DataSourceClass = "B1A7C2E1-4D3F-4A6B-9E21-0A5C6D7E8F90";
        public const string SessionClass = "B1A7C2E1-4D3F-4A6B-9E21-0A5C6D7E8F91";
        public const string CommandClass = "B1A7C2E1-4D3F-4A6B-9E21-0A5C6D7E8F92";
        public const string RowsetClass = "B1A7C2E1-4D3F-4A6B-9E21-0A5C6D7E8F93";

        public const string IID_IDBInitialize = "0c733a8b-2a1c-11ce-ade5-00aa0044773d";
        public const string IID_IDBProperties = "0c733a8a-2a1c-11ce-ade5-00aa0044773d";
        public const string IID_IDBCreateSession = "0c733a5d-2a1c-11ce-ade5-00aa0044773d";
        public const string IID_IDBCreateCommand = "0c733a1d-2a1c-11ce-ade5-00aa0044773d";
        public const string IID_ICommand = "0c733a63-2a1c-11ce-ade5-00aa0044773d";
        public const string IID_ICommandText = "0c733a27-2a1c-11ce-ade5-00aa0044773d";
        public const string IID_IColumnsInfo = "0c733a11-2a1c-11ce-ade5-00aa0044773d";
        public const string IID_IAccessor = "0c733a8c-2a1c-11ce-ade5-00aa0044773d";
        public const string IID_IRowset = "0c733a7c-2a1c-11ce-ade5-00aa0044773d";
        public const string IID_IRowsetInfo = "0c733a55-2a1c-11ce-ade5-00aa0044773d";
        public const string IID_IConvertType = "0c733a88-2a1c-11ce-ade5-00aa0044773d";
        public const string IID_ISessionProperties = "0c733a85-2a1c-11ce-ade5-00aa0044773d";
        public const string IID_ICommandProperties = "0c733a79-2a1c-11ce-ade5-00aa0044773d";
        public const string IID_ISupportErrorInfo = "DF0B3D60-548F-101B-8E65-08002B2BD119";

        public const string DBPROPSET_DATASOURCEINFO = "c8b522bb-5cf3-11ce-ade5-00aa0044773d";
        public const string DBPROPSET_DBINIT = "c8b522bc-5cf3-11ce-ade5-00aa0044773d";
        public const string DBPROPSET_ROWSET = "c8b522be-5cf3-11ce-ade5-00aa0044773d";
        public const string DBPROPSET_SESSION = "c8b522c6-5cf3-11ce-ade5-00aa0044773d";
        public const string DBGUID_DEFAULT = "c8b521fb-5cf3-11ce-ade5-00aa0044773d";
    }

    // ---- Native structures (Wine IDL, x64 -> #pragma pack(8)) -----------------

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct DBID
    {
        public Guid uGuid;      // union { GUID guid; GUID *pguid; }  (16 bytes)
        public uint eKind;      // DBKIND
        public IntPtr uName;    // union { LPOLESTR name; ULONG ulPropid; } (8 bytes)
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct VARIANT
    {
        public ushort vt;
        public ushort wReserved1;
        public ushort wReserved2;
        public ushort wReserved3;
        public IntPtr data1;    // start of the value union
        public IntPtr data2;    // remainder of the union (DECIMAL etc.)
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct DBPROPIDSET
    {
        public IntPtr rgPropertyIDs;
        public uint cPropertyIDs;
        public Guid guidPropertySet;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct DBPROP
    {
        public uint dwPropertyID;
        public uint dwOptions;
        public uint dwStatus;
        public DBID colid;      // 32 bytes
        public VARIANT vValue;  // 24 bytes
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct DBPROPSET
    {
        public IntPtr rgProperties;
        public uint cProperties;
        public Guid guidPropertySet;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct DBPROPINFO
    {
        public IntPtr pwszDescription;
        public uint dwPropertyID;
        public uint dwFlags;
        public ushort vtType;
        public VARIANT vValues;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct DBPROPINFOSET
    {
        public IntPtr rgPropertyInfos;
        public uint cPropertyInfos;
        public Guid guidPropertySet;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct DBCOLUMNINFO
    {
        public IntPtr pwszName;
        public IntPtr pTypeInfo;
        public ulong iOrdinal;      // DBORDINAL
        public uint dwFlags;
        public ulong ulColumnSize;  // DBLENGTH
        public ushort wType;        // DBTYPE
        public byte bPrecision;
        public byte bScale;
        public DBID columnid;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct DBBINDING
    {
        public ulong iOrdinal;      // DBORDINAL
        public ulong obValue;       // DBBYTEOFFSET
        public ulong obLength;      // DBBYTEOFFSET
        public ulong obStatus;      // DBBYTEOFFSET
        public IntPtr pTypeInfo;
        public IntPtr pObject;
        public IntPtr pBindExt;
        public uint dwPart;
        public uint dwMemOwner;
        public uint eParamIO;
        public ulong cbMaxLen;      // DBLENGTH
        public uint dwFlags;
        public ushort wType;        // DBTYPE
        public byte bPrecision;
        public byte bScale;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct DBPARAMS
    {
        public IntPtr pData;
        public ulong cParamSets;    // DB_UPARAMS
        public ulong hAccessor;     // HACCESSOR
    }

    internal static class Trace
    {
        private static readonly object Sync = new object();
        private static readonly string FilePath = @"D:\Code\Program\Z-Everything\Worktree\v0.1.0\OleDbProvider\trace.log";
        public static void Dump(string label, IntPtr p, int bytes)
        {
            try
            {
                var sb = new StringBuilder();
                for (int i = 0; i < bytes; i += 16)
                {
                    sb.Append(" [").Append(i.ToString("X4")).Append("] ");
                    int n = Math.Min(16, bytes - i);
                    for (int j = 0; j < n; j++) sb.Append(Marshal.ReadByte(p, i + j).ToString("X2"));
                }
                Write(label + ":" + sb);
            }
            catch (Exception e) { Write(label + " DUMP ERROR: " + e.Message); }
        }

        public static void Sets(uint cSets, IntPtr rgSets)
        {
            try
            {
                int size = Marshal.SizeOf(typeof(DBPROPIDSET));
                var sb = new StringBuilder();
                for (uint i = 0; i < cSets; i++)
                {
                    var ds = (DBPROPIDSET)Marshal.PtrToStructure(IntPtr.Add(rgSets, (int)(i * (uint)size)), typeof(DBPROPIDSET));
                    IntPtr elem = IntPtr.Add(rgSets, (int)(i * (uint)size));
                    var raw = new StringBuilder();
                    for (int k = 0; k < 96; k++)
                    {
                        if (k % 16 == 0) raw.Append(" [").Append(k).Append("] ");
                        raw.Append(Marshal.ReadByte(elem, k).ToString("X2"));
                    }
                    Write("  RAW[" + i + "]: " + raw + " (guidOff=" + Marshal.OffsetOf(typeof(DBPROPIDSET), "guidPropertySet") + " size=" + size + ")");
                    sb.Append("{").Append(ds.guidPropertySet).Append(" n=").Append(ds.cPropertyIDs).Append(" ids=");
                    for (uint j = 0; j < ds.cPropertyIDs && j < 200; j++)
                        sb.Append(unchecked((uint)Marshal.ReadInt32(ds.rgPropertyIDs, (int)(j * 4))).ToString("X4")).Append(",");
                    sb.Append("} ");
                }
                Write("  REQ: " + sb);
            }
            catch (Exception e) { Write("  REQ ERROR: " + e.Message); }
        }

        public static void Write(string line)
        {
            try { lock (Sync) { File.AppendAllText(FilePath, DateTime.Now.ToString("HH:mm:ss.fff") + " " + line + Environment.NewLine); } }
            catch (Exception) { }
        }
    }

    // ---- COM interfaces (local vtable order, InterfaceIsIUnknown) -------------

    [ComVisible(true), ComImport, Guid(Ids.IID_IDBInitialize), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IDBInitialize
    {
        int Initialize();
        int Uninitialize();
    }

    [ComVisible(true), ComImport, Guid(Ids.IID_IDBProperties), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IDBProperties
    {
        int GetProperties(uint cPropertyIDSets, IntPtr rgPropertyIDSets, ref uint pcPropertySets, out IntPtr prgPropertySets);
        int GetPropertyInfo(uint cPropertyIDSets, IntPtr rgPropertyIDSets, ref uint pcPropertyInfoSets, out IntPtr prgPropertyInfoSets, out IntPtr ppDescBuffer);
        int SetProperties(uint cPropertySets, IntPtr rgPropertySets);
    }

    [ComVisible(true), ComImport, Guid(Ids.IID_IDBCreateSession), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IDBCreateSession
    {
        int CreateSession(IntPtr pUnkOuter, ref Guid riid, out IntPtr ppDBSession);
    }

    [ComVisible(true), ComImport, Guid(Ids.IID_IDBCreateCommand), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IDBCreateCommand
    {
        int CreateCommand(IntPtr pUnkOuter, ref Guid riid, out IntPtr ppCommand);
    }

    [ComVisible(true), ComImport, Guid(Ids.IID_ISessionProperties), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface ISessionProperties
    {
        int GetProperties(uint cPropertyIDSets, IntPtr rgPropertyIDSets, ref uint pcPropertySets, out IntPtr prgPropertySets);
        int SetProperties(uint cPropertySets, IntPtr rgPropertySets);
    }

    [ComVisible(true), ComImport, Guid(Ids.IID_ICommand), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface ICommand
    {
        int Cancel();
        int Execute(IntPtr pUnkOuter, ref Guid riid, IntPtr pParams, out long pcRowsAffected, out IntPtr ppRowset);
        int GetDBSession(ref Guid riid, out IntPtr ppSession);
    }

    [ComVisible(true), ComImport, Guid(Ids.IID_ICommandText), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface ICommandText : ICommand
    {
        int GetCommandText(ref Guid pguidDialect, out IntPtr ppwszCommand);
        int SetCommandText(ref Guid rguidDialect, [MarshalAs(UnmanagedType.LPWStr)] string pwszCommand);
    }

    [ComVisible(true), ComImport, Guid(Ids.IID_ICommandProperties), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface ICommandProperties
    {
        int GetProperties(uint cPropertyIDSets, IntPtr rgPropertyIDSets, ref uint pcPropertySets, out IntPtr prgPropertySets);
        int SetProperties(uint cPropertySets, IntPtr rgPropertySets);
    }

    [ComVisible(true), ComImport, Guid(Ids.IID_IColumnsInfo), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IColumnsInfo
    {
        int GetColumnInfo(ref ulong columns, out IntPtr colinfo, out IntPtr stringsbuffer);
        int MapColumnIDs(ulong columnIds, IntPtr dbids, IntPtr columns);
    }

    [ComVisible(true), ComImport, Guid(Ids.IID_IAccessor), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAccessor
    {
        int AddRefAccessor(ulong hAccessor, IntPtr pcRefCount);
        int CreateAccessor(uint dwAccessorFlags, ulong cBindings, IntPtr rgBindings, ulong cbRowSize, out ulong phAccessor, IntPtr rgStatus);
        int GetBindings(ulong hAccessor, out uint pdwAccessorFlags, ref ulong pcBindings, out IntPtr prgBindings);
        int ReleaseAccessor(ulong hAccessor, IntPtr pcRefCount);
    }

    [ComVisible(true), ComImport, Guid(Ids.IID_IConvertType), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IConvertType
    {
        int CanConvert(ushort from, ushort to, uint flags);
    }

    [ComVisible(true), ComImport, Guid(Ids.IID_IRowset), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IRowset
    {
        int AddRefRows(ulong cRows, IntPtr rghRows, IntPtr rgRefCounts, IntPtr rgRowStatus);
        int GetData(ulong hRow, ulong hAccessor, IntPtr pData);
        int GetNextRows(IntPtr hReserved, long lRowsOffset, long cRows, out ulong pcRowsObtained, out IntPtr prghRows);
        int ReleaseRows(ulong cRows, IntPtr rghRows, IntPtr rgRowOptions, IntPtr rgRefCounts, IntPtr rgRowStatus);
        int RestartPosition(IntPtr hReserved);
    }

    [ComVisible(true), ComImport, Guid(Ids.IID_IRowsetInfo), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IRowsetInfo
    {
        int GetProperties(uint cPropertyIDSets, IntPtr rgPropertyIDSets, ref uint pcPropertySets, out IntPtr prgPropertySets);
        int GetReferencedRowset(ulong iOrdinal, ref Guid riid, out IntPtr ppReferencedRowset);
        int GetSpecification(ref Guid riid, out IntPtr ppSpecification);
    }

    [ComVisible(true), ComImport, Guid(Ids.IID_ISupportErrorInfo), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface ISupportErrorInfo
    {
        int InterfaceSupportsErrorInfo(ref Guid riid);
    }

    // ---- Property engine ------------------------------------------------------

    internal sealed class PropDef
    {
        public readonly uint Id;
        public readonly ushort Vt;
        public readonly uint Flags;
        public readonly object Value;
        public readonly bool Supported;

        public PropDef(uint id, ushort vt, uint flags, object value) : this(id, vt, flags, value, true) { }

        public PropDef(uint id, ushort vt, uint flags, object value, bool supported)
        {
            Id = id; Vt = vt; Flags = flags; Value = value; Supported = supported;
        }
    }

    internal static class Native
    {
        public static IntPtr Alloc(int size)
        {
            IntPtr p = Marshal.AllocCoTaskMem(size);
            if (p == IntPtr.Zero) throw new OutOfMemoryException();
            Zero(p, size);
            return p;
        }

        public static void Zero(IntPtr p, int size)
        {
            for (int i = 0; i < size; i++) Marshal.WriteByte(p, i, 0);
        }

        public static void WriteVariant(IntPtr p, ushort vt, object value)
        {
            Zero(p, 24);
            Marshal.WriteInt16(p, 0, unchecked((short)vt));
            switch (vt)
            {
                case 8:  // VT_BSTR
                    Marshal.WriteIntPtr(p, 8, value == null ? IntPtr.Zero : Marshal.StringToBSTR((string)value));
                    break;
                case 3:  // VT_I4
                    Marshal.WriteInt32(p, 8, Convert.ToInt32(value));
                    break;
                case 2:  // VT_I2
                    Marshal.WriteInt16(p, 8, unchecked((short)Convert.ToInt32(value)));
                    break;
                case 11: // VT_BOOL
                    Marshal.WriteInt16(p, 8, Convert.ToInt32(value) != 0 ? (short)-1 : (short)0);
                    break;
                case 20: // VT_I8
                    Marshal.WriteInt64(p, 8, Convert.ToInt64(value));
                    break;
                default:
                    Marshal.WriteIntPtr(p, 8, IntPtr.Zero);
                    break;
            }
        }

        public static void WriteGuid(IntPtr p, Guid guid)
        {
            byte[] bytes = guid.ToByteArray();
            for (int i = 0; i < 16; i++) Marshal.WriteByte(p, i, bytes[i]);
        }
    }

    internal sealed class PropStore
    {
        private const uint READ = 0x0200;
        private const uint WRITE = 0x0400;

        private static readonly Dictionary<Guid, Guid> AllSets = new Dictionary<Guid, Guid>
        {
            { new Guid("c8b522c0-5cf3-11ce-ade5-00aa0044773d"), new Guid(Ids.DBPROPSET_DATASOURCEINFO) }, // DATASOURCEALL
            { new Guid("c8b522c1-5cf3-11ce-ade5-00aa0044773d"), new Guid(Ids.DBPROPSET_DATASOURCEINFO) }, // DATASOURCEINFOALL
            { new Guid("c8b522c2-5cf3-11ce-ade5-00aa0044773d"), new Guid(Ids.DBPROPSET_ROWSET) },         // ROWSETALL
            { new Guid("c8b522c6-5cf3-11ce-ade5-00aa0044773d"), new Guid(Ids.DBPROPSET_SESSION) },       // SESSIONALL (same GUID)
            { new Guid("c8b522c7-5cf3-11ce-ade5-00aa0044773d"), new Guid(Ids.DBPROPSET_SESSION) },       // SESSIONALL
            { new Guid("c8b522ca-5cf3-11ce-ade5-00aa0044773d"), new Guid(Ids.DBPROPSET_DBINIT) },        // DBINITALL
        };

        private readonly Dictionary<Guid, PropDef[]> _sets = new Dictionary<Guid, PropDef[]>();

        public void Add(Guid setGuid, params PropDef[] defs)
        {
            _sets[setGuid] = defs;
        }

        private List<KeyValuePair<Guid, PropDef[]>> Select(uint cSets, IntPtr rgSets)
        {
            var result = new List<KeyValuePair<Guid, PropDef[]>>();
            if (cSets == 0 || rgSets == IntPtr.Zero)
            {
                foreach (var kv in _sets) result.Add(kv);
                return result;
            }

            int idsetSize = Marshal.SizeOf(typeof(DBPROPIDSET));
            for (uint i = 0; i < cSets; i++)
            {
                var ds = (DBPROPIDSET)Marshal.PtrToStructure(IntPtr.Add(rgSets, (int)(i * (uint)idsetSize)), typeof(DBPROPIDSET));
                Guid lookup = ds.guidPropertySet;
                Guid effective;
                if (AllSets.TryGetValue(lookup, out effective)) lookup = effective;
                PropDef[] defs;
                if (!_sets.TryGetValue(lookup, out defs))
                {
                    // Some ADO/OLE DB Service builds hand us a DBPROPIDSET whose guidPropertySet
                    // is misaligned. Fall back to matching by property IDs.
                    if (ds.cPropertyIDs > 0 && ds.rgPropertyIDs != IntPtr.Zero)
                    {
                        int bestCount = -1;
                        foreach (var candidate in _sets)
                        {
                            int hits = 0;
                            for (uint j = 0; j < ds.cPropertyIDs; j++)
                            {
                                uint id = unchecked((uint)Marshal.ReadInt32(ds.rgPropertyIDs, (int)(j * 4)));
                                foreach (var d in candidate.Value) if (d.Id == id) { hits++; break; }
                            }
                            if (hits > bestCount) { bestCount = hits; lookup = candidate.Key; defs = candidate.Value; }
                        }
                        if (bestCount <= 0) continue;
                    }
                    else continue;
                }

                if (ds.cPropertyIDs == 0 || ds.rgPropertyIDs == IntPtr.Zero)
                {
                    result.Add(new KeyValuePair<Guid, PropDef[]>(lookup, defs));
                }
                else
                {
                    var selected = new List<PropDef>();
                    for (uint j = 0; j < ds.cPropertyIDs; j++)
                    {
                        uint id = unchecked((uint)Marshal.ReadInt32(ds.rgPropertyIDs, (int)(j * 4)));
                        bool found = false;
                        foreach (var d in defs)
                        {
                            if (d.Id == id) { selected.Add(d); found = true; break; }
                        }
                        if (!found) selected.Add(new PropDef(id, 0, 0, null, false));
                    }
                    result.Add(new KeyValuePair<Guid, PropDef[]>(lookup, selected.ToArray()));
                }
            }
            return result;
        }

        private static string PropDesc(uint id)
        {
            switch (id)
            {
                case 0x00007: return "Integrated Security";
                case 0x0003b: return "Data Source";
                case 0x0003c: return "Window Handle";
                case 0x000ba: return "Locale Identifier";
                case 0x0003e: return "Location";
                case 0x000f8: return "OLE DB Services";
                case 0x00040: return "Prompt";
                case 0x000a0: return "Extended Properties";
                case 0x20000: return "Single Data Layer Provider Config";
                case 0x10000: return "Data Layer Provider Configs";
                default: return "";
            }
        }

        public int GetInfo(uint cSets, IntPtr rgSets, ref uint pcSets, out IntPtr ppSets, out IntPtr ppDesc)
        {
            ppSets = IntPtr.Zero;
            ppDesc = IntPtr.Zero;
            var selected = Select(cSets, rgSets);
            if (selected.Count == 0) { pcSets = 0; Trace.Write("PropStore.GetInfo EMPTY"); return 0; }

            int infoSize = Marshal.SizeOf(typeof(DBPROPINFO));   // 48
            int setSize = Marshal.SizeOf(typeof(DBPROPINFOSET)); // 32

            // One contiguous description buffer; each entry is "PROP_XXXXXXXX\0".
            var desc = new StringBuilder();
            var descOffsets = new List<int>();
            foreach (var kv in selected)
                foreach (var d in kv.Value)
                {
                    descOffsets.Add(desc.Length);
                    desc.Append(PropDesc(d.Id)).Append('\0');
                }
            string allDesc = desc.ToString();
            IntPtr descBuf = Native.Alloc(allDesc.Length * 2);
            Marshal.Copy(allDesc.ToCharArray(), 0, descBuf, allDesc.Length);
            ppDesc = descBuf;

            IntPtr setsPtr = Native.Alloc(setSize * selected.Count);
            int descIndex = 0;
            for (int i = 0; i < selected.Count; i++)
            {
                var kv = selected[i];
                var defs = kv.Value;
                IntPtr infos = Native.Alloc(infoSize * Math.Max(1, defs.Length));
                for (int j = 0; j < defs.Length; j++)
                {
                    IntPtr e = IntPtr.Add(infos, j * infoSize);
                    Marshal.WriteIntPtr(e, 0, IntPtr.Add(descBuf, descOffsets[descIndex++] * 2));
                    Marshal.WriteInt32(e, 8, unchecked((int)defs[j].Id));
                    Marshal.WriteInt32(e, 12, unchecked((int)defs[j].Flags));
                    Marshal.WriteInt16(e, 16, unchecked((short)defs[j].Vt));
                    Native.WriteVariant(IntPtr.Add(e, 24), 0, null); // vValues: VT_EMPTY (native provider does this)
                }
                IntPtr setPtr = IntPtr.Add(setsPtr, i * setSize);
                Marshal.WriteIntPtr(setPtr, 0, infos);
                Marshal.WriteInt32(setPtr, 8, defs.Length);
                Native.WriteGuid(IntPtr.Add(setPtr, 12), kv.Key);
            }
            pcSets = (uint)selected.Count;
            ppSets = setsPtr;
            Trace.Dump("OUR-INFOSET", setsPtr, 32);
            Trace.Dump("OUR-INFO0-4", Marshal.ReadIntPtr(setsPtr, 0), 48 * 5);
            Trace.Dump("OUR-DESC", descBuf, 256);
            Trace.Write("PropStore.GetInfo DONE sets=" + selected.Count);
            return 0;
        }

        public int GetProps(uint cSets, IntPtr rgSets, ref uint pcSets, out IntPtr ppSets)
        {
            ppSets = IntPtr.Zero;
            var selected = Select(cSets, rgSets);
            if (selected.Count == 0) { pcSets = 0; return 0; }

            int propSize = Marshal.SizeOf(typeof(DBPROP));   // 72
            int setSize = Marshal.SizeOf(typeof(DBPROPSET)); // 32
            IntPtr setsPtr = Native.Alloc(setSize * selected.Count);

            for (int i = 0; i < selected.Count; i++)
            {
                var kv = selected[i];
                var defs = kv.Value;
                IntPtr props = Native.Alloc(propSize * Math.Max(1, defs.Length));
                for (int j = 0; j < defs.Length; j++)
                {
                    IntPtr e = IntPtr.Add(props, j * propSize);
                    Marshal.WriteInt32(e, 0, unchecked((int)defs[j].Id)); // dwPropertyID
                    Marshal.WriteInt32(e, 4, 1);                         // dwOptions = DBPROPOPTIONS_OPTIONAL
                    Marshal.WriteInt32(e, 8, defs[j].Supported ? 0 : 1); // dwStatus: OK / NOTSUPPORTED
                    // colid (offset 16, 32 bytes) left as DB_NULLID
                    // Some properties report a type in GetPropertyInfo but return VT_EMPTY in GetProperties.
                    ushort valueVt = (defs[j].Id == 0x3c || defs[j].Id == 0x20000 || defs[j].Id == 0x10000)
                        ? (ushort)0 : defs[j].Vt;
                    Native.WriteVariant(IntPtr.Add(e, 48), valueVt, defs[j].Value);
                }
                IntPtr setPtr = IntPtr.Add(setsPtr, i * setSize);
                Marshal.WriteIntPtr(setPtr, 0, props);
                Marshal.WriteInt32(setPtr, 8, defs.Length);
                Native.WriteGuid(IntPtr.Add(setPtr, 12), kv.Key);
            }
            pcSets = (uint)selected.Count;
            ppSets = setsPtr;
            Trace.Dump("OUR-PROPSET", setsPtr, 32);
            Trace.Dump("OUR-PROP0-4", Marshal.ReadIntPtr(setsPtr, 0), 72 * 5);
            Trace.Write("PropStore.GetProps DONE sets=" + selected.Count);
            return 0;
        }

        public int SetProps(uint cSets, IntPtr rgSets)
        {
            if (rgSets == IntPtr.Zero) return 0;
            int setSize = Marshal.SizeOf(typeof(DBPROPSET));
            int propSize = Marshal.SizeOf(typeof(DBPROP));
            for (uint i = 0; i < cSets; i++)
            {
                var set = (DBPROPSET)Marshal.PtrToStructure(IntPtr.Add(rgSets, (int)(i * (uint)setSize)), typeof(DBPROPSET));
                if (set.rgProperties == IntPtr.Zero) continue;
                for (uint j = 0; j < set.cProperties; j++)
                {
                    IntPtr p = IntPtr.Add(set.rgProperties, (int)(j * (uint)propSize));
                    Marshal.WriteInt32(p, 8, 0); // dwStatus = DBPROPSTATUS_OK (accept everything)
                }
            }
            return 0;
        }

        public static PropDef[] InitProps(string providerString, string dataSource)
        {
            return new[]
            {
                new PropDef(0x00007, 8, 0x610, ""),       // DBPROP_AUTH_INTEGRATED      (VT_BSTR)
                new PropDef(0x0003b, 8, 0x610, "SystemIndex"), // DBPROP_INIT_DATASOURCE
                new PropDef(0x0003c, 3, 0x610, 0),       // DBPROP_INIT_HWND            (VT_I4, value VT_EMPTY)
                new PropDef(0x000ba, 3, 0x610, 2052),    // DBPROP_INIT_LCID            (VT_I4)
                new PropDef(0x0003e, 8, 0x80000210, "."), // DBPROP_INIT_LOCATION
                new PropDef(0x000f8, 3, 0x610, -1),      // DBPROP_INIT_OLEDBSERVICES
                new PropDef(0x00040, 2, 0x610, 4),       // DBPROP_INIT_PROMPT          (VT_I2)
                new PropDef(0x000a0, 8, 0x610, ""),      // DBPROP_INIT_PROVIDERSTRING
                new PropDef(0x20000, 13, 0x608, null),   // Single Data Layer Provider Config (value VT_EMPTY)
                new PropDef(0x10000, 13, 0x608, null)    // Data Layer Provider Configs (value VT_EMPTY)
            };
        }

        public static PropDef[] DataSourceInfoProps()
        {
            return new[]
            {
                new PropDef(0x60, 8, READ, "Z-Everything OLE DB Provider"),       // DBPROP_PROVIDERNAME
                new PropDef(0x62, 8, READ, "0.1.0"),                             // DBPROP_PROVIDERVER
                new PropDef(0x61, 8, READ, "02.05"),                             // DBPROP_PROVIDEROLEDBVER
                new PropDef(0xeb, 8, READ, "Z-Everything OLE DB Provider"),       // DBPROP_PROVIDERFRIENDLYNAME
                new PropDef(0x28, 8, READ, "Everything"),                        // DBPROP_DBMSNAME
                new PropDef(0x29, 8, READ, "1.5"),                               // DBPROP_DBMSVER
                new PropDef(0x26, 8, READ, "Windows"),                           // DBPROP_DATASOURCENAME
                new PropDef(0x27, 11, READ, -1),                                 // DBPROP_DATASOURCEREADONLY
                new PropDef(0x6d, 3, READ, 0x00000001),                          // DBPROP_SQLSUPPORT (ODBC minimum)
                new PropDef(0x69, 3, READ, 1),                                   // DBPROP_ROWTHREADMODEL (free thread)
                new PropDef(0x87, 11, READ, -1),                                 // DBPROP_ISupportErrorInfo
                new PropDef(0x75, 3, READ, 0),                                   // DBPROP_UPDATABILITY (read only)
                new PropDef(0x4e, 3, READ, 0),                                   // DBPROP_MEMORYUSAGE
                new PropDef(0x77, 11, READ, -1)                                  // DBPROP_STRONGIDENTITY
            };
        }

        public static PropDef[] SessionProps()
        {
            return new[]
            {
                new PropDef(0xbe, 3, READ | WRITE, 1)   // DBPROP_SESS_AUTOCOMMITISOLEVELS
            };
        }

        public static PropDef[] RowSetProps()
        {
            return new[]
            {
                new PropDef(0x79, 11, READ, -1),  // DBPROP_IAccessor
                new PropDef(0x7a, 11, READ, -1),  // DBPROP_IColumnsInfo
                new PropDef(0x7e, 11, READ, -1),  // DBPROP_IRowset
                new PropDef(0x81, 11, READ, -1),  // DBPROP_IRowsetInfo
                new PropDef(0xc2, 11, READ, -1),  // DBPROP_IConvertType
                new PropDef(0x13, 11, READ | WRITE, -1), // DBPROP_CANHOLDROWS
                new PropDef(0x12, 11, READ | WRITE, 0),  // DBPROP_CANFETCHBACKWARDS
                new PropDef(0x15, 11, READ | WRITE, 0),  // DBPROP_CANSCROLLBACKWARDS
                new PropDef(0x0e, 11, READ | WRITE, 0),  // DBPROP_BOOKMARKS
                new PropDef(0x75, 3, READ | WRITE, 0),   // DBPROP_UPDATABILITY
                new PropDef(0x49, 3, READ | WRITE, 0),   // DBPROP_MAXROWS
                new PropDef(0x6c, 11, READ | WRITE, 0)   // DBPROP_SERVERCURSOR
            };
        }
    }

    internal static class ComQuery
    {
        // Return the exact interface pointer requested by the OLE DB consumer.
        public static IntPtr Interface(object obj, Guid riid)
        {
            if (riid == Guid.Empty) return Marshal.GetIUnknownForObject(obj);
            IntPtr unk = Marshal.GetIUnknownForObject(obj);
            try
            {
                IntPtr ppv;
                int hr = Marshal.QueryInterface(unk, ref riid, out ppv);
                if (hr < 0) throw new COMException("QueryInterface failed", hr);
                return ppv;
            }
            finally
            {
                Marshal.Release(unk);
            }
        }

        public static int SupportsErrorInfo(ref Guid riid) { return 1; } // S_FALSE: no IErrorInfo provided
    }

    // ---- Everything SDK query -------------------------------------------------

    internal sealed class EverythingRow
    {
        public string Name = "";
        public string Path = "";
        public string Size = "";
        public string Modified = "";
        public string Created = "";
    }

    internal static class EverythingQuery
    {
        [DllImport("Everything64.dll", EntryPoint = "Everything_SetSearchW", CharSet = CharSet.Unicode)]
        private static extern void SetSearch(string query);
        [DllImport("Everything64.dll", EntryPoint = "Everything_SetRequestFlags")]
        private static extern void SetRequestFlags(uint flags);
        [DllImport("Everything64.dll", EntryPoint = "Everything_SetMax")]
        private static extern void SetMax(uint max);
        [DllImport("Everything64.dll", EntryPoint = "Everything_QueryW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool QueryNative([MarshalAs(UnmanagedType.Bool)] bool wait);
        [DllImport("Everything64.dll", EntryPoint = "Everything_GetNumResults")]
        private static extern uint GetNumResults();
        [DllImport("Everything64.dll", EntryPoint = "Everything_GetResultFullPathNameW", CharSet = CharSet.Unicode)]
        private static extern uint GetResultFullPathName(uint index, [Out] char[] buffer, uint size);
        [DllImport("Everything64.dll", EntryPoint = "Everything_GetResultSize")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetResultSize(uint index, out long size);
        [DllImport("Everything64.dll", EntryPoint = "Everything_GetResultDateModified")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetResultDateModified(uint index, out long fileTime);
        [DllImport("Everything64.dll", EntryPoint = "Everything_GetResultDateCreated")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetResultDateCreated(uint index, out long fileTime);
        [DllImport("Everything64.dll", EntryPoint = "Everything_Reset")]
        private static extern void Reset();

        public static List<EverythingRow> Run(string sql)
        {
            var result = new List<EverythingRow>();
            try
            {
                var terms = ParseTerms(sql);
                if (terms.Count == 0) return result;

                Reset();
                SetRequestFlags(0x00000004 | 0x00000010 | 0x00000040 | 0x00000020);
                SetMax(5000);
                SetSearch(string.Join(" ", terms.ToArray()));
                if (!QueryNative(true)) return result;

                var count = GetNumResults();
                var buffer = new char[1024];
                for (uint i = 0; i < count; i++)
                {
                    var length = GetResultFullPathName(i, buffer, (uint)buffer.Length);
                    if (length == 0) continue;
                    var path = new string(buffer, 0, (int)Math.Min(length, (uint)buffer.Length));
                    long size = 0;
                    GetResultSize(i, out size);
                    long modified = 0;
                    GetResultDateModified(i, out modified);
                    long created = 0;
                    GetResultDateCreated(i, out created);
                    result.Add(new EverythingRow
                    {
                        Name = System.IO.Path.GetFileName(path),
                        Path = path,
                        Size = size.ToString(),
                        Modified = FormatTime(modified),
                        Created = FormatTime(created)
                    });
                }
            }
            catch (Exception)
            {
                // A provider must never leak exceptions to Explorer / the search indexer.
            }
            return result;
        }

        private static string FormatTime(long fileTime)
        {
            if (fileTime == 0) return "";
            try { return DateTime.FromFileTimeUtc(fileTime).ToLocalTime().ToString("yyyy-MM-dd HH:mm"); }
            catch (Exception) { return ""; }
        }

        private static List<string> ParseTerms(string sql)
        {
            var terms = new List<string>();
            foreach (Match match in Regex.Matches(sql, @"'(?:''|[^'])*'|\""(?:\""\""|[^\""])*\""", RegexOptions.Singleline))
            {
                var value = match.Value.Trim('\'', '"').Replace("''", "'").Replace("\"\"", "\"").Trim();
                if (value.Length == 0 || value.StartsWith("System.", StringComparison.OrdinalIgnoreCase)) continue;
                value = value.TrimEnd('*');
                if (value.Length > 0) terms.Add(value);
            }

            if (terms.Count == 0)
            {
                var contains = Regex.Match(sql, @"(?i)(?:CONTAINS|FREETEXT)\s*\(\s*\*\s*,\s*'(?<term>[^']+)'", RegexOptions.Singleline);
                if (contains.Success) terms.Add(contains.Groups["term"].Value.Trim().TrimEnd('*'));
            }

            return terms.Distinct().Take(20).ToList();
        }
    }

    // ---- COM classes ----------------------------------------------------------

    [ComVisible(true), Guid(Ids.DataSourceClass), ClassInterface(ClassInterfaceType.None)]
    public sealed class ZEverythingDataSource : IDBInitialize, IDBProperties, IDBCreateSession, ISupportErrorInfo
    {
        private string _providerString = "";
        private string _dataSource = "Windows";

        private PropStore Store
        {
            get
            {
                var store = new PropStore();
                store.Add(new Guid(Ids.DBPROPSET_DBINIT), PropStore.InitProps(_providerString, _dataSource));
                store.Add(new Guid(Ids.DBPROPSET_DATASOURCEINFO), PropStore.DataSourceInfoProps());
                return store;
            }
        }

        public int Initialize() { Trace.Write("DS.Initialize"); return 0; }
        public int Uninitialize() { Trace.Write("DS.Uninitialize"); return 0; }

        public int GetProperties(uint cPropertyIDSets, IntPtr rgPropertyIDSets, ref uint pcPropertySets, out IntPtr prgPropertySets)
        {
            Trace.Write("DS.GetProperties cSets=" + cPropertyIDSets);
            Trace.Sets(cPropertyIDSets, rgPropertyIDSets);
            return Store.GetProps(cPropertyIDSets, rgPropertyIDSets, ref pcPropertySets, out prgPropertySets);
        }

        public int GetPropertyInfo(uint cPropertyIDSets, IntPtr rgPropertyIDSets, ref uint pcPropertyInfoSets, out IntPtr prgPropertyInfoSets, out IntPtr ppDescBuffer)
        {
            Trace.Write("DS.GetPropertyInfo cSets=" + cPropertyIDSets);
            Trace.Sets(cPropertyIDSets, rgPropertyIDSets);
            return Store.GetInfo(cPropertyIDSets, rgPropertyIDSets, ref pcPropertyInfoSets, out prgPropertyInfoSets, out ppDescBuffer);
        }

        public int SetProperties(uint cPropertySets, IntPtr rgPropertySets)
        {
            Trace.Write("DS.SetProperties cSets=" + cPropertySets);
            // Remember values ADO supplied, then mark every property as accepted.
            int setSize = Marshal.SizeOf(typeof(DBPROPSET));
            int propSize = Marshal.SizeOf(typeof(DBPROP));
            var dbinit = new Guid(Ids.DBPROPSET_DBINIT);
            try
            {
                for (uint i = 0; i < cPropertySets && rgPropertySets != IntPtr.Zero; i++)
                {
                    var set = (DBPROPSET)Marshal.PtrToStructure(IntPtr.Add(rgPropertySets, (int)(i * (uint)setSize)), typeof(DBPROPSET));
                    for (uint j = 0; j < set.cProperties && set.rgProperties != IntPtr.Zero; j++)
                    {
                        IntPtr p = IntPtr.Add(set.rgProperties, (int)(j * (uint)propSize));
                        uint id = unchecked((uint)Marshal.ReadInt32(p, 0));
                        ushort vt = unchecked((ushort)Marshal.ReadInt16(p, 48));
                        string s = "";
                        if (vt == 8) // VT_BSTR only
                        {
                            IntPtr valuePtr = Marshal.ReadIntPtr(p, 48 + 8);
                            if (valuePtr != IntPtr.Zero) s = Marshal.PtrToStringBSTR(valuePtr) ?? "";
                        }
                        if (set.guidPropertySet == dbinit)
                        {
                            if (id == 0xa0) _providerString = s ?? "";
                            else if (id == 0x3b) _dataSource = s ?? "";
                        }
                    }
                }
            }
            catch (Exception) { }
            return Store.SetProps(cPropertySets, rgPropertySets);
        }

        public int CreateSession(IntPtr pUnkOuter, ref Guid riid, out IntPtr ppDBSession)
        {
            Trace.Write("DS.CreateSession riid=" + riid);
            ppDBSession = IntPtr.Zero;
            try
            {
                var session = new ZEverythingSession(_providerString);
                ppDBSession = ComQuery.Interface(session, riid);
                return 0;
            }
            catch (Exception) { return unchecked((int)0x80004005); }
        }

        public int InterfaceSupportsErrorInfo(ref Guid riid)
        {
            Trace.Write("DS.SupportsErrorInfo riid=" + riid);
            return ComQuery.SupportsErrorInfo(ref riid);
        }
    }

    [ComVisible(true), Guid(Ids.SessionClass), ClassInterface(ClassInterfaceType.None)]
    public sealed class ZEverythingSession : IDBCreateSession, IDBCreateCommand, ISessionProperties, ISupportErrorInfo
    {
        private readonly string _providerString;
        private readonly PropStore _store = new PropStore();

        internal ZEverythingSession(string providerString)
        {
            _providerString = providerString;
            _store.Add(new Guid(Ids.DBPROPSET_SESSION), PropStore.SessionProps());
        }

        public int CreateSession(IntPtr pUnkOuter, ref Guid riid, out IntPtr ppDBSession)
        {
            ppDBSession = IntPtr.Zero;
            return unchecked((int)0x80004002); // E_NOINTERFACE: sessions are created from the data source only
        }

        public int CreateCommand(IntPtr pUnkOuter, ref Guid riid, out IntPtr ppCommand)
        {
            Trace.Write("SES.CreateCommand riid=" + riid);
            ppCommand = IntPtr.Zero;
            try
            {
                var command = new ZEverythingCommand();
                ppCommand = ComQuery.Interface(command, riid);
                return 0;
            }
            catch (Exception) { return unchecked((int)0x80004005); }
        }

        public int GetProperties(uint cPropertyIDSets, IntPtr rgPropertyIDSets, ref uint pcPropertySets, out IntPtr prgPropertySets)
        {
            return _store.GetProps(cPropertyIDSets, rgPropertyIDSets, ref pcPropertySets, out prgPropertySets);
        }

        public int SetProperties(uint cPropertySets, IntPtr rgPropertySets)
        {
            return _store.SetProps(cPropertySets, rgPropertySets);
        }

        public int InterfaceSupportsErrorInfo(ref Guid riid) { return ComQuery.SupportsErrorInfo(ref riid); }
    }

    [ComVisible(true), Guid(Ids.CommandClass), ClassInterface(ClassInterfaceType.None)]
    public sealed class ZEverythingCommand : ICommandText, ICommandProperties, IColumnsInfo, IAccessor, IConvertType, ISupportErrorInfo
    {
        private string _text = "";
        private readonly List<DBBINDING> _bindings = new List<DBBINDING>();
        private readonly PropStore _store = new PropStore();
        private static readonly string[] ColumnNames = { "System.ItemNameDisplay", "System.ItemUrl", "System.Size", "System.DateModified", "System.DateCreated" };

        internal ZEverythingCommand()
        {
            _store.Add(new Guid(Ids.DBPROPSET_ROWSET), PropStore.RowSetProps());
        }

        public int Cancel() { return 0; }

        public int Execute(IntPtr pUnkOuter, ref Guid riid, IntPtr pParams, out long pcRowsAffected, out IntPtr ppRowset)
        {
            Trace.Write("CMD.Execute riid=" + riid + " text=" + _text);
            pcRowsAffected = 0;
            ppRowset = IntPtr.Zero;
            try
            {
                var rows = EverythingQuery.Run(_text);
                var rowset = new ZEverythingRowset(rows, _bindings);
                ppRowset = ComQuery.Interface(rowset, riid == Guid.Empty ? new Guid(Ids.IID_IRowset) : riid);
                pcRowsAffected = rows.Count;
                return 0;
            }
            catch (Exception) { return unchecked((int)0x80004005); }
        }

        public int GetDBSession(ref Guid riid, out IntPtr ppSession)
        {
            ppSession = IntPtr.Zero;
            return unchecked((int)0x80004002);
        }

        public int GetCommandText(ref Guid pguidDialect, out IntPtr ppwszCommand)
        {
            ppwszCommand = Marshal.StringToCoTaskMemUni(_text);
            return 0;
        }

        public int SetCommandText(ref Guid rguidDialect, [MarshalAs(UnmanagedType.LPWStr)] string pwszCommand)
        {
            Trace.Write("CMD.SetCommandText len=" + (pwszCommand == null ? -1 : pwszCommand.Length));
            _text = pwszCommand ?? "";
            return 0;
        }

        public int GetProperties(uint cPropertyIDSets, IntPtr rgPropertyIDSets, ref uint pcPropertySets, out IntPtr prgPropertySets)
        {
            return _store.GetProps(cPropertyIDSets, rgPropertyIDSets, ref pcPropertySets, out prgPropertySets);
        }

        public int SetProperties(uint cPropertySets, IntPtr rgPropertySets)
        {
            return _store.SetProps(cPropertySets, rgPropertySets);
        }

        public int GetColumnInfo(ref ulong columns, out IntPtr colinfo, out IntPtr stringsbuffer)
        {
            Trace.Write("CMD.GetColumnInfo");
            int count = ColumnNames.Length;
            int infoSize = Marshal.SizeOf(typeof(DBCOLUMNINFO)); // 80
            colinfo = Native.Alloc(infoSize * count);

            var names = new StringBuilder();
            var offsets = new List<int>();
            foreach (var name in ColumnNames) { offsets.Add(names.Length); names.Append(name).Append('\0'); }
            string all = names.ToString();
            stringsbuffer = Native.Alloc(all.Length * 2);
            Marshal.Copy(all.ToCharArray(), 0, stringsbuffer, all.Length);

            for (int i = 0; i < count; i++)
            {
                IntPtr e = IntPtr.Add(colinfo, i * infoSize);
                IntPtr namePtr = IntPtr.Add(stringsbuffer, offsets[i] * 2);
                Marshal.WriteIntPtr(e, 0, namePtr);              // pwszName
                Marshal.WriteIntPtr(e, 8, IntPtr.Zero);          // pTypeInfo
                Marshal.WriteInt64(e, 16, (long)(i + 1));        // iOrdinal
                Marshal.WriteInt32(e, 24, 0x00000040);           // dwFlags = DBCOLUMNFLAGS_MAYBENULL
                Marshal.WriteInt64(e, 32, 512);                  // ulColumnSize
                Marshal.WriteInt16(e, 40, 8);                    // wType = DBTYPE_BSTR
                Marshal.WriteByte(e, 42, 0);                     // bPrecision
                Marshal.WriteByte(e, 43, 0);                     // bScale
                // columnid at offset 48: DBKIND_NAME with pwszName in uName (offset 48+24=72)
                Marshal.WriteIntPtr(e, 48, IntPtr.Zero);         // uGuid
                Marshal.WriteInt32(e, 64, 2);                    // eKind = DBKIND_NAME
                Marshal.WriteIntPtr(e, 72, namePtr);             // uName
            }
            columns = (ulong)count;
            return 0;
        }

        public int MapColumnIDs(ulong columnIds, IntPtr dbids, IntPtr columns) { return 0; }

        public int AddRefAccessor(ulong hAccessor, IntPtr pcRefCount) { return 0; }

        public int CreateAccessor(uint dwAccessorFlags, ulong cBindings, IntPtr rgBindings, ulong cbRowSize, out ulong phAccessor, IntPtr rgStatus)
        {
            Trace.Write("CreateAccessor flags=" + dwAccessorFlags + " cBindings=" + cBindings + " rowSize=" + cbRowSize);
            phAccessor = 1;
            _bindings.Clear();
            int size = Marshal.SizeOf(typeof(DBBINDING));
            for (ulong i = 0; i < cBindings; i++)
                _bindings.Add((DBBINDING)Marshal.PtrToStructure(IntPtr.Add(rgBindings, (int)(i * (ulong)size)), typeof(DBBINDING)));
            return 0;
        }

        public int GetBindings(ulong hAccessor, out uint pdwAccessorFlags, ref ulong pcBindings, out IntPtr prgBindings)
        {
            pdwAccessorFlags = 2;
            pcBindings = (ulong)_bindings.Count;
            prgBindings = IntPtr.Zero;
            return 0;
        }

        public int ReleaseAccessor(ulong hAccessor, IntPtr pcRefCount) { return 0; }

        public int CanConvert(ushort from, ushort to, uint flags) { return 0; }

        public int InterfaceSupportsErrorInfo(ref Guid riid) { return ComQuery.SupportsErrorInfo(ref riid); }
    }

    [ComVisible(true), Guid(Ids.RowsetClass), ClassInterface(ClassInterfaceType.None)]
    public sealed class ZEverythingRowset : IRowset, IRowsetInfo, IColumnsInfo, IAccessor, IConvertType, ISupportErrorInfo
    {
        private static readonly string[] ColumnNames = { "System.ItemNameDisplay", "System.ItemUrl", "System.Size", "System.DateModified", "System.DateCreated" };
        private readonly List<EverythingRow> _rows;
        private readonly List<DBBINDING> _bindings;
        private readonly PropStore _store = new PropStore();
        private long _position;

        internal ZEverythingRowset(List<EverythingRow> rows, List<DBBINDING> bindings)
        {
            _rows = rows;
            _bindings = bindings;
            _store.Add(new Guid(Ids.DBPROPSET_ROWSET), PropStore.RowSetProps());
        }

        public int AddRefRows(ulong cRows, IntPtr rghRows, IntPtr rgRefCounts, IntPtr rgRowStatus) { return 0; }

        public int GetData(ulong hRow, ulong hAccessor, IntPtr pData)
        {
            Trace.Write("RS.GetData hRow=" + hRow + " hAccessor=" + hAccessor);
            try
            {
                var index = (int)(hRow - 1);
                if (index < 0 || index >= _rows.Count) return 1;
                var row = _rows[index];

                foreach (var binding in _bindings)
                {
                    int ordinal = (int)binding.iOrdinal - 1;
                    if (ordinal < 0 || ordinal >= ColumnNames.Length) continue;

                    string value;
                    switch (ordinal)
                    {
                        case 0: value = row.Name; break;
                        case 1: value = row.Path; break;
                        case 2: value = row.Size; break;
                        case 3: value = row.Modified; break;
                        default: value = row.Created; break;
                    }

                    IntPtr target = IntPtr.Add(pData, (int)binding.obValue);
                    if (binding.wType == 8) // DBTYPE_BSTR
                    {
                        Marshal.WriteIntPtr(target, Marshal.StringToBSTR(value));
                    }
                    else if (binding.wType == 12) // DBTYPE_VARIANT
                    {
                        Native.WriteVariant(target, 8, value);
                    }
                    else // DBTYPE_WSTR / DBTYPE_STR
                    {
                        int maxChars = (int)(binding.cbMaxLen / (ulong)(binding.wType == 130 ? 2 : 1));
                        int len = Math.Min(value.Length, Math.Max(0, maxChars - 1));
                        string clipped = value.Substring(0, len);
                        if (binding.wType == 130) // DBTYPE_WSTR
                        {
                            Marshal.Copy(clipped.ToCharArray(), 0, target, len);
                            Marshal.WriteInt16(IntPtr.Add(target, len * 2), 0);
                        }
                        else // DBTYPE_STR
                        {
                            var bytes = Encoding.Default.GetBytes(clipped);
                            Marshal.Copy(bytes, 0, target, Math.Min(bytes.Length, maxChars - 1));
                            Marshal.WriteByte(IntPtr.Add(target, Math.Min(bytes.Length, maxChars - 1)), 0);
                        }
                    }

                    if ((binding.dwPart & 2) != 0 && binding.obLength != 0)
                    {
                        long byteLen = binding.wType == 130 ? value.Length * 2L : value.Length;
                        if (binding.wType == 8 || binding.wType == 12) byteLen = value.Length * 2L;
                        Marshal.WriteInt64(IntPtr.Add(pData, (int)binding.obLength), byteLen);
                    }
                    if ((binding.dwPart & 4) != 0 && binding.obStatus != 0)
                        Marshal.WriteInt32(IntPtr.Add(pData, (int)binding.obStatus), 0); // DBSTATUS_S_OK
                }
                return 0;
            }
            catch (Exception) { return 1; }
        }

        public int GetNextRows(IntPtr hReserved, long lRowsOffset, long cRows, out ulong pcRowsObtained, out IntPtr prghRows)
        {
            Trace.Write("RS.GetNextRows off=" + lRowsOffset + " cRows=" + cRows);
            pcRowsObtained = 0;
            prghRows = IntPtr.Zero;
            try
            {
                if (lRowsOffset != 0) _position = Math.Max(0, _position + lRowsOffset);
                if (cRows <= 0) return 0;

                long available = Math.Min(cRows, _rows.Count - _position);
                if (available <= 0) return 1; // S_FALSE / DB_E_NOMORERECORDS

                prghRows = Native.Alloc((int)available * IntPtr.Size);
                for (long i = 0; i < available; i++)
                    Marshal.WriteIntPtr(IntPtr.Add(prghRows, (int)(i * IntPtr.Size)), (IntPtr)(_position + i + 1));
                _position += available;
                pcRowsObtained = (ulong)available;
                return available < cRows ? 1 : 0;
            }
            catch (Exception) { return 1; }
        }

        public int ReleaseRows(ulong cRows, IntPtr rghRows, IntPtr rgRowOptions, IntPtr rgRefCounts, IntPtr rgRowStatus) { return 0; }
        public int RestartPosition(IntPtr hReserved) { _position = 0; return 0; }

        public int GetProperties(uint cPropertyIDSets, IntPtr rgPropertyIDSets, ref uint pcPropertySets, out IntPtr prgPropertySets)
        {
            return _store.GetProps(cPropertyIDSets, rgPropertyIDSets, ref pcPropertySets, out prgPropertySets);
        }

        public int GetReferencedRowset(ulong iOrdinal, ref Guid riid, out IntPtr ppReferencedRowset)
        {
            ppReferencedRowset = IntPtr.Zero;
            return 1;
        }

        public int GetSpecification(ref Guid riid, out IntPtr ppSpecification)
        {
            ppSpecification = IntPtr.Zero;
            return 1;
        }

        public int GetColumnInfo(ref ulong columns, out IntPtr colinfo, out IntPtr stringsbuffer)
        {
            int count = ColumnNames.Length;
            int infoSize = Marshal.SizeOf(typeof(DBCOLUMNINFO));
            colinfo = Native.Alloc(infoSize * count);

            var names = new StringBuilder();
            var offsets = new List<int>();
            foreach (var name in ColumnNames) { offsets.Add(names.Length); names.Append(name).Append('\0'); }
            string all = names.ToString();
            stringsbuffer = Native.Alloc(all.Length * 2);
            Marshal.Copy(all.ToCharArray(), 0, stringsbuffer, all.Length);

            for (int i = 0; i < count; i++)
            {
                IntPtr e = IntPtr.Add(colinfo, i * infoSize);
                IntPtr namePtr = IntPtr.Add(stringsbuffer, offsets[i] * 2);
                Marshal.WriteIntPtr(e, 0, namePtr);
                Marshal.WriteIntPtr(e, 8, IntPtr.Zero);
                Marshal.WriteInt64(e, 16, (long)(i + 1));
                Marshal.WriteInt32(e, 24, 0x00000040);
                Marshal.WriteInt64(e, 32, 512);
                Marshal.WriteInt16(e, 40, 8);
                Marshal.WriteIntPtr(e, 48, IntPtr.Zero);
                Marshal.WriteInt32(e, 64, 2);
                Marshal.WriteIntPtr(e, 72, namePtr);
            }
            columns = (ulong)count;
            return 0;
        }

        public int MapColumnIDs(ulong columnIds, IntPtr dbids, IntPtr columns) { return 0; }

        public int AddRefAccessor(ulong hAccessor, IntPtr pcRefCount) { return 0; }

        public int CreateAccessor(uint dwAccessorFlags, ulong cBindings, IntPtr rgBindings, ulong cbRowSize, out ulong phAccessor, IntPtr rgStatus)
        {
            Trace.Write("CreateAccessor flags=" + dwAccessorFlags + " cBindings=" + cBindings + " rowSize=" + cbRowSize);
            phAccessor = 1;
            _bindings.Clear();
            int size = Marshal.SizeOf(typeof(DBBINDING));
            for (ulong i = 0; i < cBindings; i++)
                _bindings.Add((DBBINDING)Marshal.PtrToStructure(IntPtr.Add(rgBindings, (int)(i * (ulong)size)), typeof(DBBINDING)));
            return 0;
        }

        public int GetBindings(ulong hAccessor, out uint pdwAccessorFlags, ref ulong pcBindings, out IntPtr prgBindings)
        {
            pdwAccessorFlags = 2;
            pcBindings = (ulong)_bindings.Count;
            prgBindings = IntPtr.Zero;
            return 0;
        }

        public int ReleaseAccessor(ulong hAccessor, IntPtr pcRefCount) { return 0; }

        public int CanConvert(ushort from, ushort to, uint flags) { return 0; }

        public int InterfaceSupportsErrorInfo(ref Guid riid) { return ComQuery.SupportsErrorInfo(ref riid); }
    }
}



