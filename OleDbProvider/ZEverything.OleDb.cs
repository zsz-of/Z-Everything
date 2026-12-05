using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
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
    }

    [ComImport, Guid(Ids.IID_IDBInitialize), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IDBInitialize
    {
        int Initialize();
        int Uninitialize();
    }

    internal struct DBPROPIDSET
    {
        public IntPtr rgPropertyIDs;
        public uint cPropertyIDs;
        public Guid guidPropertySet;
    }

    internal struct DBID
    {
        public Guid uGuid;
        public uint eKind;
        public IntPtr uName;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct VARIANT
    {
        public ushort vt;
        public ushort wReserved1;
        public ushort wReserved2;
        public ushort wReserved3;
        public IntPtr data1;
        public IntPtr data2;
    }

    internal struct DBPROP
    {
        public uint dwPropertyID;
        public uint dwOptions;
        public uint dwStatus;
        public DBID colid;
        public VARIANT vValue;
    }

    internal struct DBPROPSET
    {
        public IntPtr rgProperties;
        public uint cProperties;
        public Guid guidPropertySet;
    }

    [ComImport, Guid(Ids.IID_IDBProperties), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IDBProperties
    {
        int GetProperties(uint cPropertyIDSets, IntPtr rgPropertyIDSets, ref uint pcPropertySets, out IntPtr prgPropertySets);
        int GetPropertyInfo(uint cPropertyIDSets, IntPtr rgPropertyIDSets, ref uint pcPropertyInfoSets, out IntPtr prgPropertyInfoSets, out IntPtr ppDescBuffer);
        int SetProperties(uint cPropertySets, IntPtr rgPropertySets);
    }

    [ComImport, Guid(Ids.IID_IDBCreateSession), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IDBCreateSession
    {
        int CreateSession(IntPtr pUnkOuter, ref Guid riid, out IntPtr ppDBSession);
    }

    [ComImport, Guid(Ids.IID_IDBCreateCommand), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IDBCreateCommand
    {
        int CreateCommand(IntPtr pUnkOuter, ref Guid riid, out IntPtr ppCommand);
    }

    internal struct DBPARAMS
    {
        public IntPtr pData;
        public ulong cParamSets;
        public ulong hAccessor;
    }

    [ComImport, Guid(Ids.IID_ICommand), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ICommand
    {
        int Cancel();
        int Execute(IntPtr pUnkOuter, ref Guid riid, IntPtr pParams, out long pcRowsAffected, out IntPtr ppRowset);
        int GetDBSession(ref Guid riid, out IntPtr ppSession);
    }

    [ComImport, Guid(Ids.IID_ICommandText), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ICommandText : ICommand
    {
        int GetCommandText(ref Guid pguidDialect, out IntPtr ppwszCommand);
        int SetCommandText(ref Guid rguidDialect, [MarshalAs(UnmanagedType.LPWStr)] string pwszCommand);
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct DBCOLUMNINFO
    {
        [MarshalAs(UnmanagedType.LPWStr)] public string pwszName;
        public IntPtr pTypeInfo;
        public ulong iOrdinal;
        public uint dwFlags;
        public ulong ulColumnSize;
        public ushort wType;
        public byte bPrecision;
        public byte bScale;
        public DBID columnid;
    }

    [ComImport, Guid(Ids.IID_IColumnsInfo), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IColumnsInfo
    {
        int GetColumnInfo(ref ulong columns, out IntPtr colinfo, out IntPtr stringsbuffer);
        int MapColumnIDs(ulong columnIds, IntPtr dbids, IntPtr columns);
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct DBBINDING
    {
        public ulong iOrdinal;
        public ulong obValue;
        public ulong obLength;
        public ulong obStatus;
        public IntPtr pTypeInfo;
        public IntPtr pObject;
        public IntPtr pBindExt;
        public uint dwPart;
        public uint dwMemOwner;
        public uint eParamIO;
        public ulong cbMaxLen;
        public uint dwFlags;
        public ushort wType;
        public byte bPrecision;
        public byte bScale;
    }

    [ComImport, Guid(Ids.IID_IAccessor), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAccessor
    {
        int AddRefAccessor(ulong hAccessor, IntPtr pcRefCount);
        int CreateAccessor(uint dwAccessorFlags, ulong cBindings, IntPtr rgBindings, ulong cbRowSize, out ulong phAccessor, IntPtr rgStatus);
        int GetBindings(ulong hAccessor, out uint pdwAccessorFlags, ref ulong pcBindings, out IntPtr prgBindings);
        int ReleaseAccessor(ulong hAccessor, IntPtr pcRefCount);
    }

    [ComImport, Guid(Ids.IID_IConvertType), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IConvertType
    {
        int CanConvert(ushort from, ushort to, uint flags);
    }

    [ComImport, Guid(Ids.IID_IRowset), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IRowset
    {
        int AddRefRows(ulong cRows, IntPtr rghRows, IntPtr rgRefCounts, IntPtr rgRowStatus);
        int GetData(ulong hRow, ulong hAccessor, IntPtr pData);
        int GetNextRows(IntPtr hReserved, long lRowsOffset, long cRows, out ulong pcRowsObtained, out IntPtr prghRows);
        int ReleaseRows(ulong cRows, IntPtr rghRows, IntPtr rgRowOptions, IntPtr rgRefCounts, IntPtr rgRowStatus);
        int RestartPosition(IntPtr hReserved);
    }

    [ComImport, Guid(Ids.IID_IRowsetInfo), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IRowsetInfo
    {
        int GetProperties(uint cPropertyIDSets, IntPtr rgPropertyIDSets, ref uint pcPropertySets, out IntPtr prgPropertySets);
        int GetReferencedRowset(ulong iOrdinal, ref Guid riid, out IntPtr ppReferencedRowset);
        int GetSpecification(ref Guid riid, out IntPtr ppSpecification);
    }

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
                if (terms.Count == 0)
                {
                    return result;
                }

                Reset();
                SetRequestFlags(0x00000004 | 0x00000010 | 0x00000040 | 0x00000020);
                SetMax(5000);
                SetSearch(string.Join(" ", terms.ToArray()));
                if (!QueryNative(true))
                {
                    return result;
                }

                var count = GetNumResults();
                var buffer = new char[1024];
                for (uint i = 0; i < count; i++)
                {
                    var length = GetResultFullPathName(i, buffer, (uint)buffer.Length);
                    if (length == 0)
                    {
                        continue;
                    }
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
                // 提供程序不能把异常抛给 Explorer/SearchIndexer。
            }
            return result;
        }

        private static string FormatTime(long fileTime)
        {
            if (fileTime == 0)
            {
                return "";
            }
            try
            {
                return DateTime.FromFileTimeUtc(fileTime).ToLocalTime().ToString("yyyy-MM-dd HH:mm");
            }
            catch (Exception)
            {
                return "";
            }
        }

        private static List<string> ParseTerms(string sql)
        {
            var terms = new List<string>();
            foreach (Match match in Regex.Matches(sql, @"'(?:''|[^'])*'|\""(?:\""\""|[^\""])*\""", RegexOptions.Singleline))
            {
                var value = match.Value.Trim('\'', '"').Replace("''", "'").Replace("\"\"", "\"").Trim();
                if (value.Length == 0 || value.StartsWith("System.", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                value = value.TrimEnd('*');
                if (value.Length > 0)
                {
                    terms.Add(value);
                }
            }

            if (terms.Count == 0)
            {
                var contains = Regex.Match(sql, @"(?i)(?:CONTAINS|FREETEXT)\s*\(\s*\*\s*,\s*'(?<term>[^']+)'", RegexOptions.Singleline);
                if (contains.Success)
                {
                    terms.Add(contains.Groups["term"].Value.Trim().TrimEnd('*'));
                }
            }

            return terms.Distinct().Take(20).ToList();
        }
    }

    [ComVisible(true), Guid(Ids.DataSourceClass), ClassInterface(ClassInterfaceType.None)]
    public sealed class ZEverythingDataSource : IDBInitialize, IDBProperties, IDBCreateSession
    {
        public int Initialize() { return 0; }
        public int Uninitialize() { return 0; }

        public int GetProperties(uint cPropertyIDSets, IntPtr rgPropertyIDSets, ref uint pcPropertySets, out IntPtr prgPropertySets)
        {
            pcPropertySets = 0;
            prgPropertySets = IntPtr.Zero;
            return 0;
        }

        public int GetPropertyInfo(uint cPropertyIDSets, IntPtr rgPropertyIDSets, ref uint pcPropertyInfoSets, out IntPtr prgPropertyInfoSets, out IntPtr ppDescBuffer)
        {
            pcPropertyInfoSets = 0;
            prgPropertyInfoSets = IntPtr.Zero;
            ppDescBuffer = IntPtr.Zero;
            return 0;
        }

        public int SetProperties(uint cPropertySets, IntPtr rgPropertySets) { return 0; }

        public int CreateSession(IntPtr pUnkOuter, ref Guid riid, out IntPtr ppDBSession)
        {
            ppDBSession = IntPtr.Zero;
            try
            {
                var session = new ZEverythingSession();
                var ptr = Marshal.GetIUnknownForObject(session);
                if (riid == typeof(IDBCreateSession).GUID)
                {
                    ppDBSession = Marshal.GetComInterfaceForObject(session, typeof(IDBCreateSession));
                }
                else if (riid == Guid.Empty)
                {
                    ppDBSession = ptr;
                }
                else
                {
                    Marshal.Release(ptr);
                    return unchecked((int)0x80004002);
                }
                return 0;
            }
            catch (Exception)
            {
                return unchecked((int)0x80004005);
            }
        }
    }

    [ComVisible(true), Guid(Ids.SessionClass), ClassInterface(ClassInterfaceType.None)]
    public sealed class ZEverythingSession : IDBCreateCommand
    {
        public int CreateCommand(IntPtr pUnkOuter, ref Guid riid, out IntPtr ppCommand)
        {
            ppCommand = IntPtr.Zero;
            try
            {
                var command = new ZEverythingCommand();
                if (riid == typeof(IDBCreateCommand).GUID || riid == Guid.Empty)
                {
                    ppCommand = Marshal.GetComInterfaceForObject(command, typeof(ICommandText));
                    return 0;
                }
                return unchecked((int)0x80004002);
            }
            catch (Exception)
            {
                return unchecked((int)0x80004005);
            }
        }
    }

    [ComVisible(true), Guid(Ids.CommandClass), ClassInterface(ClassInterfaceType.None)]
    public sealed class ZEverythingCommand : ICommandText, IColumnsInfo, IAccessor, IConvertType
    {
        private string _text = "";
        private readonly List<DBBINDING> _bindings = new List<DBBINDING>();
        private static readonly string[] ColumnNames = { "System.ItemNameDisplay", "System.ItemUrl", "System.Size", "System.DateModified", "System.DateCreated" };

        public int Cancel() { return 0; }

        public int Execute(IntPtr pUnkOuter, ref Guid riid, IntPtr pParams, out long pcRowsAffected, out IntPtr ppRowset)
        {
            pcRowsAffected = 0;
            ppRowset = IntPtr.Zero;
            try
            {
                var rows = EverythingQuery.Run(_text);
                var rowset = new ZEverythingRowset(rows, _bindings);
                ppRowset = Marshal.GetComInterfaceForObject(rowset, typeof(IRowset));
                pcRowsAffected = rows.Count;
                return 0;
            }
            catch (Exception)
            {
                return unchecked((int)0x80004005);
            }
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
            _text = pwszCommand ?? "";
            return 0;
        }

        public int GetColumnInfo(ref ulong columns, out IntPtr colinfo, out IntPtr stringsbuffer)
        {
            columns = (ulong)ColumnNames.Length;
            colinfo = Marshal.AllocCoTaskMem(Marshal.SizeOf(typeof(DBCOLUMNINFO)) * ColumnNames.Length);
            stringsbuffer = IntPtr.Zero;
            for (var i = 0; i < ColumnNames.Length; i++)
            {
                var info = new DBCOLUMNINFO
                {
                    pwszName = ColumnNames[i],
                    iOrdinal = (ulong)(i + 1),
                    wType = 8, // DBTYPE_BSTR
                    ulColumnSize = 512
                };
                Marshal.StructureToPtr(info, IntPtr.Add(colinfo, i * Marshal.SizeOf(typeof(DBCOLUMNINFO))), false);
            }
            return 0;
        }

        public int MapColumnIDs(ulong columnIds, IntPtr dbids, IntPtr columns) { return 0; }

        public int AddRefAccessor(ulong hAccessor, IntPtr pcRefCount) { return 0; }

        public int CreateAccessor(uint dwAccessorFlags, ulong cBindings, IntPtr rgBindings, ulong cbRowSize, out ulong phAccessor, IntPtr rgStatus)
        {
            phAccessor = 1;
            _bindings.Clear();
            var size = Marshal.SizeOf(typeof(DBBINDING));
            for (ulong i = 0; i < cBindings; i++)
            {
                _bindings.Add((DBBINDING)Marshal.PtrToStructure(IntPtr.Add(rgBindings, (int)(i * (ulong)size)), typeof(DBBINDING)));
            }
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
    }

    [ComVisible(true), Guid(Ids.RowsetClass), ClassInterface(ClassInterfaceType.None)]
    public sealed class ZEverythingRowset : IRowset, IRowsetInfo, IColumnsInfo, IAccessor, IConvertType
    {
        private static readonly string[] ColumnNames = { "System.ItemNameDisplay", "System.ItemUrl", "System.Size", "System.DateModified", "System.DateCreated" };
        private readonly List<EverythingRow> _rows;
        private readonly List<DBBINDING> _bindings;
        private long _position;

        internal ZEverythingRowset(List<EverythingRow> rows, List<DBBINDING> bindings)
        {
            _rows = rows;
            _bindings = bindings;
        }

        public int AddRefRows(ulong cRows, IntPtr rghRows, IntPtr rgRefCounts, IntPtr rgRowStatus) { return 0; }

        public int GetData(ulong hRow, ulong hAccessor, IntPtr pData)
        {
            try
            {
                var index = (int)(hRow - 1);
                if (index < 0 || index >= _rows.Count)
                {
                    return 1;
                }
                var row = _rows[index];
                var size = Marshal.SizeOf(typeof(DBBINDING));
                foreach (var binding in _bindings)
                {
                    var ordinal = (int)binding.iOrdinal - 1;
                    if (ordinal < 0 || ordinal >= ColumnNames.Length)
                    {
                        continue;
                    }
                    string value;
                    switch (ordinal)
                    {
                        case 0: value = row.Name; break;
                        case 1: value = row.Path; break;
                        case 2: value = row.Size; break;
                        case 3: value = row.Modified; break;
                        default: value = row.Created; break;
                    }
                    var target = IntPtr.Add(pData, (int)binding.obValue);
                    if (binding.wType == 8) // DBTYPE_BSTR
                    {
                        Marshal.WriteIntPtr(target, Marshal.StringToBSTR(value));
                    }
                    else if (binding.wType == 130) // DBTYPE_WSTR
                    {
                        var chars = value.ToCharArray();
                        Marshal.Copy(chars, 0, target, Math.Min(chars.Length, (int)(binding.cbMaxLen / 2)));
                        if (binding.obLength != 0)
                        {
                            Marshal.WriteInt64(IntPtr.Add(pData, (int)binding.obLength), value.Length * 2);
                        }
                    }
                }
                return 0;
            }
            catch (Exception)
            {
                return 1;
            }
        }

        public int GetNextRows(IntPtr hReserved, long lRowsOffset, long cRows, out ulong pcRowsObtained, out IntPtr prghRows)
        {
            pcRowsObtained = 0;
            prghRows = IntPtr.Zero;
            try
            {
                if (lRowsOffset != 0)
                {
                    _position = Math.Max(0, _position + lRowsOffset);
                }
                if (cRows <= 0)
                {
                    return 0;
                }
                var available = Math.Min(cRows, _rows.Count - _position);
                if (available <= 0)
                {
                    return 1; // DB_E_NOMORERECORDS
                }
                prghRows = Marshal.AllocCoTaskMem((int)available * IntPtr.Size);
                for (long i = 0; i < available; i++)
                {
                    Marshal.WriteIntPtr(IntPtr.Add(prghRows, (int)(i * IntPtr.Size)), (IntPtr)(_position + i + 1));
                }
                _position += available;
                pcRowsObtained = (ulong)available;
                return 0;
            }
            catch (Exception)
            {
                return 1;
            }
        }

        public int ReleaseRows(ulong cRows, IntPtr rghRows, IntPtr rgRowOptions, IntPtr rgRefCounts, IntPtr rgRowStatus) { return 0; }
        public int RestartPosition(IntPtr hReserved) { _position = 0; return 0; }

        public int GetProperties(uint cPropertyIDSets, IntPtr rgPropertyIDSets, ref uint pcPropertySets, out IntPtr prgPropertySets)
        {
            pcPropertySets = 0;
            prgPropertySets = IntPtr.Zero;
            return 0;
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
            columns = (ulong)ColumnNames.Length;
            colinfo = Marshal.AllocCoTaskMem(Marshal.SizeOf(typeof(DBCOLUMNINFO)) * ColumnNames.Length);
            stringsbuffer = IntPtr.Zero;
            for (var i = 0; i < ColumnNames.Length; i++)
            {
                var info = new DBCOLUMNINFO
                {
                    pwszName = ColumnNames[i],
                    iOrdinal = (ulong)(i + 1),
                    wType = 8,
                    ulColumnSize = 512
                };
                Marshal.StructureToPtr(info, IntPtr.Add(colinfo, i * Marshal.SizeOf(typeof(DBCOLUMNINFO))), false);
            }
            return 0;
        }

        public int MapColumnIDs(ulong columnIds, IntPtr dbids, IntPtr columns) { return 0; }

        public int AddRefAccessor(ulong hAccessor, IntPtr pcRefCount) { return 0; }

        public int CreateAccessor(uint dwAccessorFlags, ulong cBindings, IntPtr rgBindings, ulong cbRowSize, out ulong phAccessor, IntPtr rgStatus)
        {
            phAccessor = 1;
            _bindings.Clear();
            var size = Marshal.SizeOf(typeof(DBBINDING));
            for (ulong i = 0; i < cBindings; i++)
            {
                _bindings.Add((DBBINDING)Marshal.PtrToStructure(IntPtr.Add(rgBindings, (int)(i * (ulong)size)), typeof(DBBINDING)));
            }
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
    }
}
