using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

string U = "users.txt", F = "friends.txt", TICKETS = "tickets.txt";
if (!File.Exists(U)) File.WriteAllText(U, "");
if (!File.Exists(F)) File.WriteAllText(F, "");
if (!File.Exists(TICKETS)) File.WriteAllText(TICKETS, "");

string HP(string p, string s) { using var d = new Rfc2898DeriveBytes(p, Convert.FromBase64String(s), 100000, HashAlgorithmName.SHA256); return Convert.ToBase64String(d.GetBytes(32)); }
string NS() { var b = new byte[16]; using var r = RandomNumberGenerator.Create(); r.GetBytes(b); return Convert.ToBase64String(b); }
bool VP(string p, string h, string s) => HP(p, s) == h;
string GC(HttpContext c) { var ck = c.Request.Cookies["csrf"]; if (!string.IsNullOrEmpty(ck)) return ck; string t = Guid.NewGuid().ToString("N"); c.Response.Cookies.Append("csrf", t); return t; }

(int Id, string Nick, string H, string Slt, int C, string Privacy) PU(string[] p)
{
    int.TryParse(p[0], out int id); int.TryParse(p[4], out int c);
    return (id, p[1], p[2], p[3], c, p.Length > 5 ? p[5] : "all");
}
(int Id, string Nick, string H, string Slt, int C, string Privacy) LU(string n)
{
    if (string.IsNullOrEmpty(n)) return (0, "", "", "", 0, "all");
    foreach (var l in File.ReadAllLines(U)) { var p = l.Split(':'); if (p.Length >= 4 && p[1] == n) return PU(p); }
    return (0, "", "", "", 0, "all");
}
void SU(string n, string h, string s) { lock (typeof(Program)) File.AppendAllText(U, $"{File.ReadAllLines(U).Length + 1}:{n}:{h}:{s}:0:all\n"); }

string PG(string t, string h, string bd) => $@"<!DOCTYPE html>
<html>
<head>
    <meta charset='UTF-8'>
    <meta name='viewport' content='width=device-width, initial-scale=1.0'>
    <title>{t} | BW</title>
    <style>
        * {{ box-sizing: border-box; margin: 0; padding: 0; }}
        body {{ background: #f5f5f5; color: #333; font-family: 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; min-height: 100vh; display: flex; flex-direction: column; }}
        header {{ background: #fff; padding: 12px 24px; display: flex; justify-content: space-between; align-items: center; border-bottom: 1px solid #e0e0e0; position: sticky; top: 0; z-index: 100; box-shadow: 0 2px 4px rgba(0,0,0,0.05); }}
        .logo {{ color: #007aff; font-size: 24px; font-weight: 900; text-decoration: none; letter-spacing: 1px; display: flex; align-items: center; gap: 8px; }}
        .logo span {{ color: #333; }}
        nav {{ display: flex; gap: 20px; align-items: center; }}
        nav a {{ color: #555; text-decoration: none; font-weight: 600; font-size: 14px; transition: 0.2s; }}
        nav a:hover {{ color: #007aff; }}
        nav b {{ color: #007aff; font-size: 14px; font-weight: 700; }}
        main {{ flex: 1; max-width: 900px; margin: 0 auto; padding: 30px 20px; width: 100%; }}
        .card {{ background: #fff; padding: 24px; border-radius: 12px; margin-bottom: 20px; box-shadow: 0 2px 8px rgba(0,0,0,0.06); border: 1px solid #e0e0e0; }}
        .card h2 {{ color: #333; margin-bottom: 15px; font-size: 22px; font-weight: 700; }}
        .card p {{ color: #666; margin-bottom: 15px; font-size: 15px; }}
        input, textarea {{ background: #f8f8f8; color: #333; border: 1px solid #ddd; padding: 14px; border-radius: 8px; width: 100%; margin-bottom: 12px; outline: none; font-size: 15px; font-family: inherit; transition: 0.2s; }}
        input:focus, textarea:focus {{ border-color: #007aff; background: #fff; box-shadow: 0 0 0 3px rgba(0, 122, 255, 0.1); }}
        input::placeholder, textarea::placeholder {{ color: #aaa; }}
        button {{ background: #007aff; color: #fff; border: none; padding: 14px 24px; border-radius: 8px; font-weight: 700; cursor: pointer; width: 100%; font-size: 16px; transition: 0.2s; }}
        button:hover {{ background: #0056b3; }}
        button:active {{ transform: scale(0.98); }}
        button.green {{ background: #34c759; }}
        button.green:hover {{ background: #248a3d; }}
        button.red {{ background: #ff3b30; }}
        button.red:hover {{ background: #c0392b; }}
        a {{ color: #007aff; text-decoration: none; font-weight: 600; }}
        a:hover {{ text-decoration: underline; }}
        .list-item {{ display: flex; justify-content: space-between; align-items: center; padding: 12px 0; border-bottom: 1px solid #eee; }}
        .list-item:last-child {{ border-bottom: none; }}
        .list-item span {{ color: #333; font-size: 15px; }}
        .list-item .value {{ color: #999; font-size: 14px; }}
    </style>
</head>
<body>
    <header>
        <a href='/' class='logo'>BW <span>BETA</span></a>
        <nav>{h}</nav>
    </header>
    <main>{bd}</main>
</body>
</html>";

string HDR(string n) { if (string.IsNullOrEmpty(n)) return "<a href='/login'>Войти</a> <a href='/register'>Регистрация</a>"; return $"<a href='/friends'>Друзья</a> <a href='/privacy'>Приватность</a> <a href='/help'>Помощь</a> <b>{n}</b> <a href='/logout'>Выйти</a>"; }

// РЕГИСТРАЦИЯ
app.MapGet("/register", (HttpContext c) => Results.Content(PG("Регистрация", HDR(null), $"<div class='card'><h2>Создать аккаунт</h2><form method='POST'><input name='nick' placeholder='Ник' required><input name='pass' type='password' placeholder='Пароль' required><button class='green'>Создать</button></form></div>"), "text/html"));
app.MapPost("/register", async (HttpContext c) => { var f = await c.Request.ReadFormAsync(); if (LU(f["nick"]).Id != 0) return Results.Content("Ник занят", "text/plain"); string salt = NS(); SU(f["nick"], HP(f["pass"], salt), salt); c.Response.Cookies.Append("session", f["nick"]); return Results.Redirect("/"); });

// ВХОД
app.MapGet("/login", (HttpContext c) => Results.Content(PG("Вход", HDR(null), $"<div class='card'><h2>Войти</h2><form method='POST'><input name='nick' placeholder='Ник' required><input name='pass' type='password' placeholder='Пароль' required><button>Войти</button></form></div>"), "text/html"));
app.MapPost("/login", async (HttpContext c) => { var f = await c.Request.ReadFormAsync(); var u = LU(f["nick"]); if (u.Id != 0 && VP(f["pass"], u.H, u.Slt)) { c.Response.Cookies.Append("session", u.Nick); return Results.Redirect("/"); } return Results.Content("Неверно", "text/plain"); });
app.MapGet("/logout", (HttpContext c) => { c.Response.Cookies.Delete("session"); return Results.Redirect("/"); });

// ГЛАВНАЯ
app.MapGet("/", (HttpContext c) => {
    string n = c.Request.Cookies["session"];
    var u = LU(n);
    return Results.Content(PG("Главная", HDR(n), $@"
    <div class='card'>
        <h2>Привет, {(string.IsNullOrEmpty(n) ? "Гость" : n)}!</h2>
        <p>Добро пожаловать в BW Beta.</p>
        {(string.IsNullOrEmpty(n) ? "" : $"<p>Приватность: <b>{u.Privacy}</b></p>")}
    </div>"), "text/html");
});

// ДРУЗЬЯ
app.MapGet("/friends", (HttpContext c) => {
    string n = c.Request.Cookies["session"]; if (n == null) return Results.Redirect("/login");
    var sb = new StringBuilder("<div class='card'><h2>Друзья</h2><form method='POST' action='/friends/add'><input name='friend' placeholder='Ник друга' required><button>Добавить</button></form><hr>");

    var friends = new List<string>();
    lock (typeof(Program))
    {
        foreach (var l in File.ReadAllLines(F))
        {
            var p = l.Split(':');
            if (p.Length == 2 && p[0] == n) friends.Add(p[1]);
        }
    }

    if (friends.Count == 0) sb.Append("<p style='color:#999;'>У вас пока нет друзей.</p>");
    else foreach (var f in friends) sb.Append($"<div class='list-item'><span>{f}</span></div>");

    sb.Append("</div>");
    return Results.Content(PG("Друзья", HDR(n), sb.ToString()), "text/html");
});

app.MapPost("/friends/add", async (HttpContext c) => {
    string n = c.Request.Cookies["session"]; if (n == null) return Results.Redirect("/login");
    var f = await c.Request.ReadFormAsync();
    string friend = f["friend"];

    if (friend != n && LU(friend).Id != 0)
    {
        lock (typeof(Program)) File.AppendAllText(F, $"{n}:{friend}\n");
    }

    return Results.Redirect("/friends");
});

// ПРИВАТНОСТЬ
app.MapGet("/privacy", (HttpContext c) => {
    string n = c.Request.Cookies["session"]; if (n == null) return Results.Redirect("/login");
    var u = LU(n);
    return Results.Content(PG("Приватность", HDR(n), $@"
    <div class='card'>
        <h2>Настройки приватности</h2>
        <p>Текущий статус: <b>{u.Privacy}</b></p>
        <form method='POST'>
            <label><input type='radio' name='privacy' value='all' {(u.Privacy == "all" ? "checked" : "")}> Все видят мой профиль</label><br>
            <label><input type='radio' name='privacy' value='friends' {(u.Privacy == "friends" ? "checked" : "")}> Только друзья</label><br>
            <label><input type='radio' name='privacy' value='nobody' {(u.Privacy == "nobody" ? "checked" : "")}> Никто</label><br>
            <button type='submit' style='margin-top:15px;'>Сохранить</button>
        </form>
    </div>"), "text/html");
});

app.MapPost("/privacy", async (HttpContext c) => {
    string n = c.Request.Cookies["session"]; if (n == null) return Results.Redirect("/login");
    var f = await c.Request.ReadFormAsync();
    var lines = File.ReadAllLines(U).ToList();
    for (int i = 0; i < lines.Count; i++)
    {
        var p = lines[i].Split(':');
        if (p.Length >= 4 && p[1] == n)
        {
            p[5] = f["privacy"];
            lines[i] = string.Join(":", p);
            break;
        }
    }
    File.WriteAllLines(U, lines);
    return Results.Redirect("/privacy");
});

// ПОМОЩЬ
app.MapGet("/help", (HttpContext c) => {
    string n = c.Request.Cookies["session"];
    return Results.Content(PG("Помощь", HDR(n), $@"
    <div class='card'>
        <h2>Центр поддержки</h2>
        <p>Будьте вежливы. Запрещены оскорбления, спам и читы.</p>
        <h3>Написать в поддержку</h3>
        <form method='POST' action='/help'>
            <input type='hidden' name='csrf' value='{GC(c)}'>
            <input name='email' type='email' placeholder='Ваш Email' required>
            <textarea name='msg' placeholder='Опишите проблему' required style='height:120px;'></textarea>
            <button>Отправить</button>
        </form>
    </div>"), "text/html");
});

app.MapPost("/help", async (HttpContext c) => {
    var f = await c.Request.ReadFormAsync();
    string email = f["email"], msg = f["msg"];
    string n = c.Request.Cookies["session"] ?? "Гость";
    if (!string.IsNullOrWhiteSpace(msg))
    {
        File.AppendAllText(TICKETS, $"{DateTime.Now:yyyy-MM-dd HH:mm}|{n}|{email}|{msg}\n");
    }
    return Results.Content(PG("Помощь", HDR(n), @"
    <div class='card' style='text-align:center;'>
        <h2 style='color:#34c759;'>✅ Заявка отправлена!</h2>
        <p>Мы свяжемся с вами в ближайшее время.</p>
        <a href='/help'>← Вернуться</a>
    </div>"), "text/html");
});

app.Run("http://localhost:3000");
