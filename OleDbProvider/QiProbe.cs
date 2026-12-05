using System;
using System.Runtime.InteropServices;

internal static class QiProbe
{
    private static readonly Guid SearchClsid = new Guid("9E175B8B-F52A-11D8-B9A5-505054503030");

    private static void Main()
    {
        Type type = Type.GetTypeFromCLSID(SearchClsid, true);
        object obj = Activator.CreateInstance(type);
        IntPtr unk = Marshal.GetIUnknownForObject(obj);
        Console.WriteLine("CoCreateInstance: OK");

        string[] names = { "IDBInitialize", "IDBProperties", "IDBCreateSession", "ISupportErrorInfo" };
        string[] guids = {
            "0c733a8b-2a1c-11ce-ade5-00aa0044773d",
            "0c733a8a-2a1c-11ce-ade5-00aa0044773d",
            "0c733a5d-2a1c-11ce-ade5-00aa0044773d",
            "DF0B3D60-548F-101B-8E65-08002B2BD119"
        };

        for (int i = 0; i < names.Length; i++)
        {
            Guid guid = new Guid(guids[i]);
            IntPtr ppv;
            int hr = Marshal.QueryInterface(unk, ref guid, out ppv);
            Console.WriteLine(names[i] + ": 0x" + hr.ToString("X8"));
            if (hr >= 0 && ppv != IntPtr.Zero) Marshal.Release(ppv);
        }

        Marshal.Release(unk);
    }
}

