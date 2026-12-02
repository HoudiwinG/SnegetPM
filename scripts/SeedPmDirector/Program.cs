using Microsoft.AspNetCore.Identity;
using Npgsql;

const string Conn =
    "Host=localhost;Port=5453;Database=sneget_pms;Username=pms;Password=pms";
const string Password = "Demo123!";
var adminId = Guid.Parse("11111111-1111-1111-1111-111111111101");
var hasher = new PasswordHasher<string>();
var hash = hasher.HashPassword("demo", Password);
var now = DateTimeOffset.UtcNow;

var accounts = new (Guid Id, string Login, string Name, string Role)[]
{
    (Guid.Parse("11111111-1111-1111-1111-111111111103"), "demo.pm", "Проектный менеджер [демо]", "ProjectManager"),
    (Guid.Parse("11111111-1111-1111-1111-111111111102"), "demo.director", "Директор [демо]", "Director"),
};

await using var conn = new NpgsqlConnection(Conn);
await conn.OpenAsync();

async Task Exec(string sql, params (string Name, object? Value)[] args)
{
    await using var cmd = new NpgsqlCommand(sql, conn);
    foreach (var (name, value) in args)
        cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
    await cmd.ExecuteNonQueryAsync();
}

foreach (var a in accounts)
{
    await Exec("""
        DELETE FROM user_role_assignments WHERE "UserId" = @id;
        DELETE FROM user_access_roles WHERE "UserId" = @id;
        DELETE FROM user_departments WHERE "UserId" = @id;
        DELETE FROM users WHERE "Id" = @id OR "Login" = @login;
        """,
        ("id", a.Id), ("login", a.Login));

    await Exec("""
        INSERT INTO users ("Id","Login","DisplayName","Email","PasswordHash","IsActive","CreatedAt")
        VALUES (@id,@login,@name,@email,@hash,TRUE,@at);
        """,
        ("id", a.Id),
        ("login", a.Login),
        ("name", a.Name),
        ("email", a.Login + "@example.local"),
        ("hash", hash),
        ("at", now));

    await Exec("""
        INSERT INTO user_role_assignments
        ("Id","UserId","Role","ScopeDepartmentId","Basis","GrantedByUserId","GrantedAt","ValidFrom","ValidTo","RevokedAt")
        VALUES (@rid,@uid,@role,NULL,'Временный локальный демо-аккаунт',@admin,@at,@from,NULL,NULL);
        """,
        ("rid", Guid.NewGuid()),
        ("uid", a.Id),
        ("role", a.Role),
        ("admin", adminId),
        ("at", now),
        ("from", now.AddYears(-1)));

    Console.WriteLine($"OK {a.Login} / {Password}  role={a.Role}");
}

Console.WriteLine("Done.");
