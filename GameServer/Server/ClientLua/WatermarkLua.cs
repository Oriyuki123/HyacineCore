using System.Globalization;
using System.Text;
using HyacineCore.Server.Configuration;
using HyacineCore.Server.Util;

namespace HyacineCore.Server.GameServer.Server.ClientLua;

/// <summary>
///     生成重写左下角水印的 Lua（4.7 时序：收到 SetClientPausedScRsp 之后推送）。
///     文案来自 <c>ServerOption.Watermark.Line1/Line2</c>，支持占位符
///     {nickname} {uid} {version} {serverName} {serverId}；留空则用内置默认。
///     同时会把客户端自带的 "UID:xxxx" 行和旧的遐蝶那句话清空，避免叠字。
/// </summary>
public static class WatermarkLua
{
    private const string ContentsPath = "/UIRoot/AboveDialog/BetaHintDialog(Clone)/Contents";
    private const string HintPath = ContentsPath + "/HintText";
    private const string VersionPath = ContentsPath + "/VersionText";

    private const string DefaultLine1 = "{nickname} · UID:{uid}";
    private const string DefaultLine2 = "{serverName} | {version}";

    public static string? Build(int uid, string? nickname)
    {
        var option = ConfigManager.Config.ServerOption.Watermark;
        if (option == null || !option.Enabled) return null;

        var name = string.IsNullOrWhiteSpace(nickname)
            ? (ConfigManager.Config.ServerOption.Language == "CHS" ? "开拓者" : "Trailblazer")
            : nickname;
        var version = "WIN" + GameConstants.GAME_VERSION;
        var serverName = ConfigManager.Config.GameServer.GameServerName;
        var serverId = ConfigManager.Config.GameServer.GameServerId.ToString();

        var line1 = Render(string.IsNullOrWhiteSpace(option.Line1) ? DefaultLine1 : option.Line1,
            name, uid, version, serverName, serverId, option, 0);
        var line2 = Render(string.IsNullOrWhiteSpace(option.Line2) ? DefaultLine2 : option.Line2,
            name, uid, version, serverName, serverId, option, 1);

        var lines = new[] { line1, line2 }.Where(x => !string.IsNullOrWhiteSpace(x)).ToArray();
        if (lines.Length == 0) return null;

        var big = option.FontSize.ToString(CultureInfo.InvariantCulture);
        var small = Math.Max(10, option.FontSize - 2).ToString(CultureInfo.InvariantCulture);

        var builder = new StringBuilder();
        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0) builder.Append('\n');
            builder.Append("<size=").Append(i == 0 ? big : small).Append('>')
                .Append(lines[i]).Append("</size>");
        }

        // 只转义引号/反斜杠，保留 <color> 富文本；换行用 Lua 的 \n
        var luaText = builder.ToString()
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("\n", "\\n");

        // 客户端的 UID 行 / 旧遐蝶文案用正则识别，识别到就清空，避免和我们的两行叠在一起
        return
            "local UE = CS.UnityEngine\n" +
            "local function __hw_text_of(go)\n" +
            "    if go == nil then return nil end\n" +
            "    local t = go:GetComponentInChildren(typeof(CS.RPG.Client.LocalizedText))\n" +
            "    if t ~= nil then return t end\n" +
            "    return go:GetComponent(typeof(UE.UI.Text))\n" +
            "end\n" +
            "local function __hw_clear_noise(contents)\n" +
            "    if contents == nil then return end\n" +
            "    local n = contents.transform.childCount\n" +
            "    for i = 0, n - 1 do\n" +
            "        local child = contents.transform:GetChild(i)\n" +
            "        local go = child.gameObject\n" +
            "        local t = __hw_text_of(go)\n" +
            "        if t ~= nil and t.text ~= nil then\n" +
            "            local raw = tostring(t.text)\n" +
            "            local plain = string.gsub(raw, \"<[^>]->\", \"\")\n" +
            "            if string.find(plain, \"[Uu][Ii][Dd]%s*[:：]%s*%d+\") ~= nil\n" +
            "                or string.find(plain, \"如果枯萎\") ~= nil then\n" +
            "                t.text = \"\"\n" +
            "            end\n" +
            "        end\n" +
            "    end\n" +
            "end\n" +
            "local function __hw_place(go, y)\n" +
            "    local rect = go:GetComponent(typeof(UE.RectTransform))\n" +
            "    if rect == nil then return end\n" +
            "    rect.anchorMin = UE.Vector2(0, 0.5)\n" +
            "    rect.anchorMax = UE.Vector2(0, 0.5)\n" +
            "    rect.pivot = UE.Vector2(0, 0.5)\n" +
            "    rect.anchoredPosition = UE.Vector2(15, y)\n" +
            "end\n" +
            "local function __hyacine_watermark()\n" +
            "    local contents = UE.GameObject.Find(\"" + ContentsPath + "\")\n" +
            "    __hw_clear_noise(contents)\n" +
            "    local go = UE.GameObject.Find(\"" + HintPath + "\")\n" +
            "    if go == nil then go = UE.GameObject.Find(\"" + VersionPath + "\") end\n" +
            "    if go == nil then return end\n" +
            "    local t = __hw_text_of(go)\n" +
            "    if t == nil then return end\n" +
            "    t.text = \"" + luaText + "\"\n" +
            "    t.horizontalOverflow = 1\n" +
            "    t.verticalOverflow = 1\n" +
            "    go:SetActive(true)\n" +
            "    __hw_place(go, 0)\n" +
            "end\n" +
            "local ok, err = pcall(__hyacine_watermark)\n" +
            "if not ok then\n" +
            "    local f = io.open(\"./watermark_error.txt\", \"w\")\n" +
            "    if f ~= nil then f:write(tostring(err)) f:close() end\n" +
            "end\n";
    }

    private static string Render(string template, string nickname, int uid, string version,
        string serverName, string serverId, WatermarkOption option, int lineIndex)
    {
        var line = template
            .Replace("{nickname}", nickname, StringComparison.Ordinal)
            .Replace("{uid}", uid.ToString(), StringComparison.Ordinal)
            .Replace("{version}", version, StringComparison.Ordinal)
            .Replace("{serverName}", serverName, StringComparison.Ordinal)
            .Replace("{serverId}", serverId, StringComparison.Ordinal);

        return option.Gradient ? Colorize(line, option, lineIndex) : Escape(line);
    }

    /// <summary>Unity 富文本没有渐变标签，按可见字符逐个上色；第二行用固定的一组颜色区分层级。</summary>
    private static string Colorize(string line, WatermarkOption option, int lineIndex)
    {
        var startHex = lineIndex == 0 ? option.GradientStartColor : "#D78BFF";
        var endHex = lineIndex == 0 ? option.GradientEndColor : "#FF69B4";

        if (!TryParseHex(startHex, out var r0, out var g0, out var b0) ||
            !TryParseHex(endHex, out var r1, out var g1, out var b1))
            return Escape(line);

        var visible = line.Count(c => c != ' ');
        if (visible <= 0) return Escape(line);

        var sb = new StringBuilder(line.Length * 24);
        var index = 0;
        foreach (var c in line)
        {
            if (c == ' ')
            {
                sb.Append(' ');
                continue;
            }

            var t = visible == 1 ? 0d : (double)index / (visible - 1);
            var r = (int)Math.Round(r0 + (r1 - r0) * t);
            var g = (int)Math.Round(g0 + (g1 - g0) * t);
            var b = (int)Math.Round(b0 + (b1 - b0) * t);
            sb.Append($"<color=#{r:X2}{g:X2}{b:X2}>{Escape(c.ToString())}</color>");
            index++;
        }

        return sb.ToString();
    }

    private static bool TryParseHex(string? hex, out int r, out int g, out int b)
    {
        r = g = b = 255;
        if (string.IsNullOrWhiteSpace(hex)) return false;

        var value = hex.TrimStart('#');
        if (value.Length != 6 ||
            !int.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb))
            return false;

        r = (rgb >> 16) & 0xFF;
        g = (rgb >> 8) & 0xFF;
        b = rgb & 0xFF;
        return true;
    }

    private static string Escape(string text)
    {
        return text.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal);
    }
}