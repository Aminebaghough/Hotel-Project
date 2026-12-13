using Microsoft.Data.SqlClient;
namespace HotelApp.Data;

public class Db(string cs)
{
    public SqlConnection Open() { var c = new SqlConnection(cs); c.Open(); return c; }

    public static SqlCommand Cmd(SqlConnection c, SqlTransaction? t, string sql, params (string, object?)[] p)
    {
        var cmd = new SqlCommand(sql, c, t);
        foreach (var (n, v) in p) cmd.Parameters.AddWithValue(n, v ?? DBNull.Value);
        return cmd;
    }
    public List<T> Query<T>(string sql, Func<SqlDataReader, T> map, params (string, object?)[] p)
    {
        using var c = Open();
        using var r = Cmd(c, null, sql, p).ExecuteReader();
        var list = new List<T>();
        while (r.Read()) list.Add(map(r));
        return list;
    }
    public int Exec(string sql, params (string, object?)[] p)
    {
        using var c = Open();
        return Cmd(c, null, sql, p).ExecuteNonQuery();
    }
}
