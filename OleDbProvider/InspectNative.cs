using System;
using System.Runtime.InteropServices;
using System.Text;

namespace InspectOleDb
{
    [ComImport, Guid("0c733a8b-2a1c-11ce-ade5-00aa0044773d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDBInitialize { int Initialize(); int Uninitialize(); }

    [ComImport, Guid("0c733a8a-2a1c-11ce-ade5-00aa0044773d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDBProperties
    {
        int GetProperties(uint cPropertyIDSets, IntPtr rgPropertyIDSets, ref uint pcPropertySets, out IntPtr prgPropertySets);
        int GetPropertyInfo(uint cPropertyIDSets, IntPtr rgPropertyIDSets, ref uint pcPropertyInfoSets, out IntPtr prgPropertyInfoSets, out IntPtr ppDescBuffer);
        int SetProperties(uint cPropertySets, IntPtr rgPropertySets);
    }

    class Program
    {
        static void Dump(string label, IntPtr p, int bytes)
        {
            Console.WriteLine(label + " @" + p.ToString("X") + ":");
            for (int i = 0; i < bytes; i += 16)
            {
                var sb = new StringBuilder();
                int n = Math.Min(16, bytes - i);
                for (int j = 0; j < n; j++) sb.Append(Marshal.ReadByte(p, i + j).ToString("X2"));
                Console.WriteLine("  [" + i.ToString("X4") + "] " + sb);
            }
        }

        static void Main()
        {
          try {
            Guid clsid = new Guid("9E175B8B-F52A-11D8-B9A5-505054503030");
            object obj = Activator.CreateInstance(Type.GetTypeFromCLSID(clsid, true));
            Console.WriteLine("Created: " + obj.GetType());
            IntPtr unk = Marshal.GetIUnknownForObject(obj);
            IntPtr ppv;
            Guid iidProps = typeof(IDBProperties).GUID;
            int hrQI = Marshal.QueryInterface(unk, ref iidProps, out ppv);
            Console.WriteLine("QI hr=0x{0:X8}", hrQI);
            if (hrQI != 0) return;
            IDBProperties props = (IDBProperties)Marshal.GetObjectForIUnknown(ppv);
            Console.WriteLine("QI IDBProperties OK");

            // DBPROPIDSET for DBPROPSET_DBINITALL (c8b522ca-5cf3-11ce-ade5-00aa0044773d)
            // native layout: ptr(0) count(8) pad(12) guid(12..27)? we test both by writing guid at 12
            IntPtr setPtr = Marshal.AllocCoTaskMem(64);
            for (int i = 0; i < 64; i++) Marshal.WriteByte(setPtr, i, 0);
            Guid dbinitAll = new Guid("c8b522ca-5cf3-11ce-ade5-00aa0044773d");
            byte[] gb = dbinitAll.ToByteArray();
            for (int i = 0; i < 16; i++) Marshal.WriteByte(setPtr, 12 + i, gb[i]);
            uint count = 1;
            uint pc = 0;
            IntPtr pInfoSets = IntPtr.Zero, pDesc = IntPtr.Zero;
            int hr = props.GetPropertyInfo(count, setPtr, ref pc, out pInfoSets, out pDesc);
            Console.WriteLine("GetPropertyInfo(DBINITALL) hr=0x{0:X8} sets={1} pSets={2} pDesc={3}", hr, pc, pInfoSets.ToInt64(), pDesc.ToInt64());
            if (hr == 0 && pc > 0 && pInfoSets != IntPtr.Zero)
            {
                Dump("DBPROPINFOSET", pInfoSets, 32 * (int)pc);
                IntPtr infos = Marshal.ReadIntPtr(pInfoSets, 0);
                uint n = unchecked((uint)Marshal.ReadInt32(pInfoSets, 8));
                Console.WriteLine("cPropertyInfos=" + n + " infosPtr=" + infos.ToString("X"));
                for (int k = 0; k < n; k++)
                {
                    IntPtr e = IntPtr.Add(infos, k * 48);
                    IntPtr desc = Marshal.ReadIntPtr(e, 0);
                    string ds = desc == IntPtr.Zero ? "" : Marshal.PtrToStringUni(desc);
                    Console.WriteLine("  INFO[{0}] id=0x{1:X} flags=0x{2:X} vt={3} desc='{4}'", k,
                        unchecked((uint)Marshal.ReadInt32(e, 8)),
                        unchecked((uint)Marshal.ReadInt32(e, 12)),
                        Marshal.ReadInt16(e, 16), ds);
                }
                Dump("DBPROPINFO[0..4]", infos, 48 * 5);
                if (pDesc != IntPtr.Zero) Dump("DESC", pDesc, 256);
            }

            // GetProperties for DBINIT with a few ids
            Guid dbinit = new Guid("c8b522bc-5cf3-11ce-ade5-00aa0044773d");
            byte[] gb2 = dbinit.ToByteArray();
            for (int i = 0; i < 16; i++) Marshal.WriteByte(setPtr, 12 + i, gb2[i]);
            Marshal.WriteIntPtr(setPtr, 0, IntPtr.Zero);
            Marshal.WriteInt32(setPtr, 8, 0);
            uint pc2 = 0;
            IntPtr pSets = IntPtr.Zero;
            hr = props.GetProperties(count, setPtr, ref pc2, out pSets);
            Console.WriteLine("GetProperties(DBINIT all) hr=0x{0:X8} sets={1} pSets={2}", hr, pc2, pSets.ToInt64());
            if (hr == 0 && pc2 > 0 && pSets != IntPtr.Zero)
            {
                Dump("DBPROPSET", pSets, 32 * (int)pc2);
                IntPtr ps = Marshal.ReadIntPtr(pSets, 0);
                uint n2 = unchecked((uint)Marshal.ReadInt32(pSets, 8));
                Console.WriteLine("cProperties=" + n2);
                Dump("DBPROP[0..5]", ps, 72 * 6);
            }

            Marshal.FreeCoTaskMem(setPtr);
          } catch (Exception e) {
            Console.WriteLine("INSPECT ERROR: " + e.GetType().FullName + " :: " + e.Message);
          }
        }
    }
}
