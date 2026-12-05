using System;
using System.Runtime.InteropServices;

namespace ZEverything.OleDb
{
    internal static class SelfTest
    {
        private static readonly Guid GuidDefault = new Guid("c8b521fb-5cf3-11ce-ade5-00aa0044773d");
        private static readonly Guid IidRowset = new Guid("0c733a7c-2a1c-11ce-ade5-00aa0044773d");

        [STAThread]
        private static int Main()
        {
            var dataSource = new ZEverythingDataSource();
            try
            {
                ((IDBInitialize)dataSource).Initialize();
                Console.WriteLine("Initialize: OK");

                var props = (IDBProperties)dataSource;
                uint count = 0;
                IntPtr infoSets = IntPtr.Zero;
                IntPtr desc = IntPtr.Zero;
                int hr = props.GetPropertyInfo(0, IntPtr.Zero, ref count, out infoSets, out desc);
                Console.WriteLine("GetPropertyInfo: hr=0x" + hr.ToString("X8") + " sets=" + count);

                count = 0;
                IntPtr propSets = IntPtr.Zero;
                hr = props.GetProperties(0, IntPtr.Zero, ref count, out propSets);
                Console.WriteLine("GetProperties: hr=0x" + hr.ToString("X8") + " sets=" + count);

                var sessionIid = typeof(IDBCreateSession).GUID;
                IntPtr sessionPtr = IntPtr.Zero;
                hr = ((IDBCreateSession)dataSource).CreateSession(IntPtr.Zero, ref sessionIid, out sessionPtr);
                Console.WriteLine("CreateSession: hr=0x" + hr.ToString("X8") + " ptr=" + (sessionPtr != IntPtr.Zero));
                var session = (IDBCreateCommand)Marshal.GetObjectForIUnknown(sessionPtr);

                var commandIid = typeof(ICommandText).GUID;
                IntPtr commandPtr = IntPtr.Zero;
                hr = session.CreateCommand(IntPtr.Zero, ref commandIid, out commandPtr);
                Console.WriteLine("CreateCommand: hr=0x" + hr.ToString("X8"));
                var command = (ICommandText)Marshal.GetObjectForIUnknown(commandPtr);

                var dialect = GuidDefault;
                command.SetCommandText(ref dialect,
                    "SELECT System.ItemNameDisplay, System.ItemUrl FROM SystemIndex WHERE CONTAINS(System.FileName, 'test')");

                var rowsetIid = IidRowset;
                IntPtr rowsetPtr = IntPtr.Zero;
                long affected = 0;
                hr = command.Execute(IntPtr.Zero, ref rowsetIid, IntPtr.Zero, out affected, out rowsetPtr);
                Console.WriteLine("Execute: hr=0x" + hr.ToString("X8") + " affected=" + affected);
                if (rowsetPtr == IntPtr.Zero)
                {
                    Console.WriteLine("RESULT: FAIL");
                    return 1;
                }

                var rowset = (IRowset)Marshal.GetObjectForIUnknown(rowsetPtr);
                var accessor = (IAccessor)rowset;

                var binding = new DBBINDING
                {
                    iOrdinal = 2,
                    obValue = 0,
                    wType = 8, // DBTYPE_BSTR
                    dwPart = 1, // DBPART_VALUE
                    cbMaxLen = 512
                };
                int bindingSize = Marshal.SizeOf(typeof(DBBINDING));
                IntPtr bindings = Marshal.AllocCoTaskMem(bindingSize);
                Marshal.StructureToPtr(binding, bindings, false);

                ulong accessorHandle = 0;
                hr = accessor.CreateAccessor(2, 1, bindings, 512, out accessorHandle, IntPtr.Zero);
                Console.WriteLine("CreateAccessor: hr=0x" + hr.ToString("X8") + " handle=" + accessorHandle);
                if (hr != 0)
                {
                    Console.WriteLine("RESULT: FAIL");
                    return 1;
                }

                ulong obtained = 0;
                IntPtr rows = IntPtr.Zero;
                hr = rowset.GetNextRows(IntPtr.Zero, 0, 5, out obtained, out rows);
                Console.WriteLine("GetNextRows: hr=0x" + hr.ToString("X8") + " rows=" + obtained);
                if (hr != 0 || obtained == 0)
                {
                    Console.WriteLine("RESULT: FAIL");
                    return 1;
                }

                var buffer = Marshal.AllocCoTaskMem(1024);
                for (ulong i = 0; i < obtained; i++)
                {
                    ulong hrow = (ulong)Marshal.ReadInt64(rows, (int)(i * 8));
                    hr = rowset.GetData(hrow, accessorHandle, buffer);
                    var path = hr == 0 ? Marshal.PtrToStringBSTR(Marshal.ReadIntPtr(buffer)) : "";
                    Console.WriteLine("  row " + i + ": " + path);
                }

                Console.WriteLine("RESULT: PASS");
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("EXCEPTION: " + ex);
                Console.WriteLine("RESULT: FAIL");
                return 1;
            }
        }
    }
}
