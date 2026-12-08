using System.Runtime.InteropServices;

namespace FootballLeagueTracker.Data;

internal sealed class SqliteDatabase : IDisposable
{
    private const int RowAvailable = 100;
    private const int Done = 101;
    private IntPtr _handle;

    static SqliteDatabase()
    {
        NativeLibrary.SetDllImportResolver(typeof(SqliteDatabase).Assembly, (name, _, _) =>
        {
            if (name != "football-sqlite") return IntPtr.Zero;
            var library = OperatingSystem.IsWindows() ? "winsqlite3.dll"
                : OperatingSystem.IsMacOS() ? "/usr/lib/libsqlite3.dylib" : "libsqlite3.so.0";
            return NativeLibrary.Load(library);
        });
    }

    public SqliteDatabase(string path)
    {
        try
        {
            Check(Native.sqlite3_open_v2(path, out _handle, 6, IntPtr.Zero));
            Check(Native.sqlite3_busy_timeout(_handle, 5000));
            Execute("PRAGMA foreign_keys = ON");
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public int Changes => Native.sqlite3_changes(_handle);
    public int LastId => checked((int)Native.sqlite3_last_insert_rowid(_handle));

    public void Execute(string sql, params object?[] values) =>
        Run(sql, values, _ => { });

    public List<T> Query<T>(string sql, Func<Row, T> select, params object?[] values)
    {
        var result = new List<T>();
        Run(sql, values, row => result.Add(select(row)));
        return result;
    }

    private void Run(string sql, object?[] values, Action<Row> read)
    {
        Check(Native.sqlite3_prepare_v2(_handle, sql, -1, out var stmt, IntPtr.Zero));
        try
        {
            for (var i = 0; i < values.Length; i++)
            {
                var position = i + 1;
                var status = values[i] switch
                {
                    int number => Native.sqlite3_bind_int(stmt, position, number),
                    string value => Native.sqlite3_bind_text(stmt, position, value, -1, new IntPtr(-1)),
                    null => Native.sqlite3_bind_null(stmt, position),
                    _ => throw new ArgumentException("Unsupported SQLite parameter.")
                };
                Check(status);
            }

            int step;
            while ((step = Native.sqlite3_step(stmt)) == RowAvailable)
            {
                read(new Row(stmt));
            }
            if (step != Done) Check(step);
        }
        finally
        {
            Native.sqlite3_finalize(stmt);
        }
    }

    private void Check(int code)
    {
        if (code == 0) return;
        var message = _handle == IntPtr.Zero ? null : Marshal.PtrToStringUTF8(Native.sqlite3_errmsg(_handle));
        throw new SqliteException(code, message ?? "SQLite operation failed.");
    }

    public void Dispose()
    {
        if (_handle == IntPtr.Zero) return;
        Native.sqlite3_close_v2(_handle);
        _handle = IntPtr.Zero;
    }

    public readonly struct Row(IntPtr statement)
    {
        public int Int(int index) => Native.sqlite3_column_int(statement, index);
        public int? NullableInt(int index) => Native.sqlite3_column_type(statement, index) == 5 ? null : Int(index);
        public string Text(int index) => Marshal.PtrToStringUTF8(Native.sqlite3_column_text(statement, index)) ?? "";
    }

    private static class Native
    {
        private const string Library = "football-sqlite";
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_open_v2([MarshalAs(UnmanagedType.LPUTF8Str)] string path, out IntPtr db, int flags, IntPtr vfs);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_close_v2(IntPtr db);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr sqlite3_errmsg(IntPtr db);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_busy_timeout(IntPtr db, int milliseconds);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_prepare_v2(IntPtr db, [MarshalAs(UnmanagedType.LPUTF8Str)] string sql, int bytes, out IntPtr stmt, IntPtr tail);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_bind_int(IntPtr stmt, int index, int value);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_bind_text(IntPtr stmt, int index, [MarshalAs(UnmanagedType.LPUTF8Str)] string value, int bytes, IntPtr destructor);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_bind_null(IntPtr stmt, int index);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_step(IntPtr stmt);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_finalize(IntPtr stmt);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_column_type(IntPtr stmt, int index);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_column_int(IntPtr stmt, int index);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr sqlite3_column_text(IntPtr stmt, int index);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_changes(IntPtr db);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern long sqlite3_last_insert_rowid(IntPtr db);
    }
}

internal sealed class SqliteException(int code, string message) : Exception(message)
{
    public bool IsConstraint => (code & 255) == 19;
}
