// ============================================================
//  StreamOverlay — WriteChat.cs (version auto-reload)
//
//  Chargé dynamiquement par le stub streamerbot/_autoload-stub.cs
//  via Roslyn — PAS de "public class CPHInline { ... }" ici, ce
//  fichier est un script top-level (comme un fichier .csx).
//
//  Équivalent fonctionnel de streamerbot/WriteChat.cs (version
//  copier-coller classique). Modifie CE fichier, pas besoin de
//  retoucher Streamer.bot : il sera relu au prochain message.
// ============================================================

// Modifier ce chemin si StreamOverlay est installé ailleurs
const string FILE_PATH = @"D:\audri\Xamp\htdocs\StreamOverlay\overlay\data\chat.json";

string ArgS(string key)
    => args.ContainsKey(key) && args[key] != null ? args[key].ToString().Trim() : "";

bool ArgB(string key)
    => args.ContainsKey(key) && args[key] != null && args[key].ToString().ToLower() == "true";

string Esc(string s)
{
    if (string.IsNullOrEmpty(s)) return "";
    return s.Replace("\\", "\\\\")
            .Replace("\"",  "\\\"")
            .Replace("\n",  "\\n")
            .Replace("\r",  "\\r")
            .Replace("\t",  "\\t");
}

// ── DONNÉES DU MESSAGE ─────────────────────────────────────
string user    = ArgS("user");
string message = ArgS("rawInput") != "" ? ArgS("rawInput") : ArgS("message");
string color   = ArgS("userColor") != "" ? ArgS("userColor") : ArgS("color");

if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(message))
{
    return true;
}

// ── BADGES / RÔLES ─────────────────────────────────────────
bool isSub         = ArgB("isSubscriber");
bool isMod         = ArgB("isModerator");
bool isVip         = ArgB("isVip");
bool isBroadcaster = ArgB("isBroadcaster");

// ── TIMESTAMP UNIQUE ───────────────────────────────────────
long ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

// ── JSON ───────────────────────────────────────────────────
string json =
    "{\n" +
    $"  \"user\":          \"{Esc(user)}\",\n" +
    $"  \"color\":         \"{Esc(color)}\",\n" +
    $"  \"message\":       \"{Esc(message)}\",\n" +
    $"  \"isSub\":         {isSub.ToString().ToLower()},\n" +
    $"  \"isMod\":         {isMod.ToString().ToLower()},\n" +
    $"  \"isVip\":         {isVip.ToString().ToLower()},\n" +
    $"  \"isBroadcaster\": {isBroadcaster.ToString().ToLower()},\n" +
    $"  \"timestamp\":     {ts}\n" +
    "}";

// Fallback polling — le WebSocket natif de Streamer.bot gère le temps réel
File.WriteAllText(FILE_PATH, json, System.Text.Encoding.UTF8);

return true;
