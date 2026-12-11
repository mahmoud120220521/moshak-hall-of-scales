using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// Arabic letters have to be joined and reversed by hand: Unity's old GUI draws them cut apart and left to right.
public static class Ar
{
    // isolated, final, initial, medial (0 = none)
    static readonly Dictionary<char, int[]> forms = new Dictionary<char, int[]>
    {
        {'ء', new[]{0xFE80}}, {'آ', new[]{0xFE81, 0xFE82}}, {'أ', new[]{0xFE83, 0xFE84}},
        {'ؤ', new[]{0xFE85, 0xFE86}}, {'إ', new[]{0xFE87, 0xFE88}}, {'ئ', new[]{0xFE89, 0xFE8A, 0xFE8B, 0xFE8C}},
        {'ا', new[]{0xFE8D, 0xFE8E}}, {'ب', new[]{0xFE8F, 0xFE90, 0xFE91, 0xFE92}}, {'ة', new[]{0xFE93, 0xFE94}},
        {'ت', new[]{0xFE95, 0xFE96, 0xFE97, 0xFE98}}, {'ث', new[]{0xFE99, 0xFE9A, 0xFE9B, 0xFE9C}},
        {'ج', new[]{0xFE9D, 0xFE9E, 0xFE9F, 0xFEA0}}, {'ح', new[]{0xFEA1, 0xFEA2, 0xFEA3, 0xFEA4}},
        {'خ', new[]{0xFEA5, 0xFEA6, 0xFEA7, 0xFEA8}}, {'د', new[]{0xFEA9, 0xFEAA}}, {'ذ', new[]{0xFEAB, 0xFEAC}},
        {'ر', new[]{0xFEAD, 0xFEAE}}, {'ز', new[]{0xFEAF, 0xFEB0}}, {'س', new[]{0xFEB1, 0xFEB2, 0xFEB3, 0xFEB4}},
        {'ش', new[]{0xFEB5, 0xFEB6, 0xFEB7, 0xFEB8}}, {'ص', new[]{0xFEB9, 0xFEBA, 0xFEBB, 0xFEBC}},
        {'ض', new[]{0xFEBD, 0xFEBE, 0xFEBF, 0xFEC0}}, {'ط', new[]{0xFEC1, 0xFEC2, 0xFEC3, 0xFEC4}},
        {'ظ', new[]{0xFEC5, 0xFEC6, 0xFEC7, 0xFEC8}}, {'ع', new[]{0xFEC9, 0xFECA, 0xFECB, 0xFECC}},
        {'غ', new[]{0xFECD, 0xFECE, 0xFECF, 0xFED0}}, {'ف', new[]{0xFED1, 0xFED2, 0xFED3, 0xFED4}},
        {'ق', new[]{0xFED5, 0xFED6, 0xFED7, 0xFED8}}, {'ك', new[]{0xFED9, 0xFEDA, 0xFEDB, 0xFEDC}},
        {'ل', new[]{0xFEDD, 0xFEDE, 0xFEDF, 0xFEE0}}, {'م', new[]{0xFEE1, 0xFEE2, 0xFEE3, 0xFEE4}},
        {'ن', new[]{0xFEE5, 0xFEE6, 0xFEE7, 0xFEE8}}, {'ه', new[]{0xFEE9, 0xFEEA, 0xFEEB, 0xFEEC}},
        {'و', new[]{0xFEED, 0xFEEE}}, {'ى', new[]{0xFEEF, 0xFEF0}}, {'ي', new[]{0xFEF1, 0xFEF2, 0xFEF3, 0xFEF4}},
    };

    static bool IsArabic(char c) => forms.ContainsKey(c);
    static bool JoinsNext(char c) => forms.TryGetValue(c, out var f) && f.Length == 4;
    static bool JoinsPrev(char c) => forms.TryGetValue(c, out var f) && f.Length > 1;

    public static bool Has(string s)
    {
        foreach (char c in s) if (c >= 0x0600 && c <= 0x06FF) return true;
        return false;
    }

    static string LamAlef(char alef, bool joined)
    {
        int iso, fin;
        switch (alef)
        {
            case 'آ': iso = 0xFEF5; fin = 0xFEF6; break;
            case 'أ': iso = 0xFEF7; fin = 0xFEF8; break;
            case 'إ': iso = 0xFEF9; fin = 0xFEFA; break;
            default: iso = 0xFEFB; fin = 0xFEFC; break;
        }
        return ((char)(joined ? fin : iso)).ToString();
    }

    static bool IsLtr(char c) => c < 0x0600 && char.IsLetterOrDigit(c);

    public static string Fix(string text)
    {
        if (string.IsNullOrEmpty(text) || !Has(text)) return text;
        var lines = text.Split('\n');
        for (int i = 0; i < lines.Length; i++) lines[i] = FixLine(lines[i]);
        return string.Join("\n", lines);
    }

    static string FixLine(string line)
    {
        var src = new StringBuilder();
        foreach (char c in line) if (!(c >= 0x064B && c <= 0x0652) && c != 0x0640) src.Append(c);
        string s = src.ToString();
        var shaped = new List<char>();
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (!IsArabic(c)) { shaped.Add(c); continue; }
            bool prevJoins = i > 0 && JoinsNext(s[i - 1]);
            if (c == 'ل' && i + 1 < s.Length && "آأإا".IndexOf(s[i + 1]) >= 0)
            {
                shaped.AddRange(LamAlef(s[i + 1], prevJoins));
                i++;
                continue;
            }
            var f = forms[c];
            bool nextJoins = JoinsNext(c) && i + 1 < s.Length && JoinsPrev(s[i + 1]);
            int form = 0;
            if (prevJoins && nextJoins) form = 3;
            else if (prevJoins) form = f.Length > 1 ? 1 : 0;
            else if (nextJoins) form = 2;
            shaped.Add((char)f[form]);
        }
        shaped.Reverse();
        // Latin words, digits and the spaces between them keep their own left-to-right order.
        int k = 0;
        while (k < shaped.Count)
        {
            if (!IsLtr(shaped[k])) { k++; continue; }
            int end = k;
            for (int j = k + 1; j < shaped.Count; j++)
            {
                char c = shaped[j];
                if (IsLtr(c) || c == '.' || c == ':' || c == '/' || c == '-') { end = j; continue; }
                if (c == ' ' && j + 1 < shaped.Count && (IsLtr(shaped[j + 1]) || shaped[j + 1] == '/' || shaped[j + 1] == '-')) continue;
                break;
            }
            shaped.Reverse(k, end - k + 1);
            k = end + 1;
        }
        return new string(shaped.ToArray());
    }
}

/// Every word the player reads, in both languages.
public static class L
{
    static readonly Dictionary<string, string[]> t = new Dictionary<string, string[]>
    {
        {"title", new[]{"MOSHAK", "موشاك"}},
        {"sub", new[]{"The Hall of Scales", "قاعة الموازين"}},
        {"by", new[]{"by mahmoud m abdalhadi", "تطوير mahmoud m abdalhadi"}},
        {"name", new[]{"Your name", "اسمك"}},
        {"start", new[]{"Start", "ابدأ"}},
        {"new", new[]{"New game", "لعبة جديدة"}},
        {"continue", new[]{"Continue", "متابعة"}},
        {"controls", new[]{"How to play", "طريقة اللعب"}},
        {"settings", new[]{"Settings", "الإعدادات"}},
        {"quit", new[]{"Quit", "خروج"}},
        {"resume", new[]{"Resume", "استمرار"}},
        {"menu", new[]{"Main menu", "القائمة الرئيسية"}},
        {"back", new[]{"Back", "رجوع"}},
        {"lang", new[]{"Language", "اللغة"}},
        {"music", new[]{"Music", "الموسيقى"}},
        {"sfx", new[]{"Sound effects", "المؤثرات الصوتية"}},
        {"quality", new[]{"Picture quality", "جودة الصورة"}},
        {"low", new[]{"Light", "خفيفة"}},
        {"high", new[]{"High", "عالية"}},
        {"qnote", new[]{"Light runs faster. High adds the painted film look.", "الخفيفة أسرع. العالية تضيف شكل الرسم السينمائي."}},
        {"saved", new[]{"Your progress saves by itself.", "تقدمك يُحفظ تلقائياً."}},
        {"tagline", new[]{"Something in this hall cannot see. It only hears.\nWalk softly, throw things, hide in barrels, reach the great door.",
                          "في هذه القاعة شيء لا يرى، لكنه يسمع.\nامشِ بهدوء، ارمِ الأشياء،\nاختبئ في البراميل، وصل إلى الباب الكبير."}},
        {"topbar", new[]{"Esc: menu     P: quality ({0})", "Esc: القائمة     P: الجودة ({0})"}},
        {"noise", new[]{"Last noise reach: {0} m", "مدى آخر صوت: {0} م"}},
        {"h_hidden", new[]{"You are hidden. Wait until it walks away, then press F to come out.", "أنت مختبئ. انتظر حتى يبتعد الوحش ثم اضغط F للخروج."}},
        {"h_chase", new[]{"RUN! Reach the great door at the far end.", "اركض! صل إلى الباب الكبير في آخر القاعة."}},
        {"h_alert", new[]{"It heard you! Get away from the noise. Press F at a barrel to hide, or stay still and sneak with Ctrl.", "سمعك الوحش! ابتعد عن مكان الصوت. اضغط F عند برميل لتختبئ، أو ابقَ ساكناً وتسلل بـ Ctrl."}},
        {"h_walk", new[]{"Walk with A / D.  Jump with Space.", "امشِ بالزرين A / D. اقفز بزر Space."}},
        {"h_jar", new[]{"Press E near a jar to pick it up. Throw it far away: the noise pulls the monster.", "اضغط E قرب جرة لتلتقطها. ارمِها بعيداً: صوتها يجذب الوحش."}},
        {"h_climb", new[]{"Climb onto the weight and the ledgers. Jump toward an edge to grab it.", "تسلّق الثقل والكتب الكبيرة. اقفز نحو الحافة لتمسكها."}},
        {"h_gap", new[]{"Something is breathing across the gap. It cannot see. It only hears. Barrels (F) hide you.", "شيء يتنفس خلف الفجوة. لا يرى، لكنه يسمع. البراميل (F) تخفيك."}},
        {"h_barrel", new[]{"Press F to hide in the barrel.", "اضغط F لتختبئ في البرميل."}},
        {"h_sneak", new[]{"Hold Ctrl to sneak. Running is loud. Throw a jar to send it the wrong way.", "اضغط Ctrl للتسلل. الجري عالي الصوت. ارمِ جرة لتضلله."}},
        {"h_descend", new[]{"It is crawling down the wall!", "الوحش ينزل عن الجدار!"}},
        {"h_hit", new[]{"Direct hit! It is stunned.", "إصابة مباشرة! الوحش مذهول."}},
        {"win", new[]{"The door is open.", "انفتح الباب."}},
        {"time", new[]{"Time", "الوقت"}},
        {"caught", new[]{"Caught", "مرات الإمساك"}},
        {"best", new[]{"Best time", "أفضل وقت"}},
        {"again", new[]{"Enter or R to play again.", "اضغط Enter أو R لتلعب من جديد."}},
        {"esc", new[]{"Esc quits.", "Esc للخروج."}},
        {"namehint", new[]{"Letters, numbers, or Arabic.", "حروف أو أرقام، عربي أو إنجليزي."}},
        {"tip", new[]{"The monster only feels noise. Throw a jar far from you to pull it away.", "الوحش يحس بالصوت فقط. ارمِ جرة بعيداً عنك لتسحبه."}},
        {"k_ad", new[]{"Walk left and right", "المشي يميناً ويساراً"}},
        {"k_ws", new[]{"Move toward the back or the front of the hall", "التحرك نحو عمق القاعة أو نحو الأمام"}},
        {"k_space", new[]{"Jump. Jump toward an edge to grab it and climb", "القفز. اقفز نحو الحافة لتمسكها وتتسلق"}},
        {"k_shift", new[]{"Run. Fast, but loud: the monster hears it far away", "الجري. سريع لكنه عالي الصوت والوحش يسمعه من بعيد"}},
        {"k_ctrl", new[]{"Sneak. Almost silent", "التسلل. شبه صامت"}},
        {"k_e", new[]{"Pick up a jar. Press again to throw it", "التقاط الجرة. اضغط ثانية لترميها"}},
        {"k_q", new[]{"Put the jar down quietly", "وضع الجرة بهدوء"}},
        {"k_f", new[]{"Hide in a barrel. Press again to come out", "الاختباء في برميل. اضغط ثانية للخروج"}},
        {"k_n", new[]{"Show or hide the sound rings", "إظهار أو إخفاء دوائر الصوت"}},
        {"k_p", new[]{"Switch between light and high quality", "التبديل بين الجودة الخفيفة والعالية"}},
        {"k_r", new[]{"Go back to the last checkpoint", "العودة لآخر نقطة حفظ"}},
        {"k_esc", new[]{"Pause menu", "قائمة الإيقاف"}},
    };

    public static string T(string key)
    {
        return t.TryGetValue(key, out var v) ? v[Settings.Lang] : key;
    }

    /// Ready to draw: shaped and reversed when the language is Arabic.
    public static string S(string key, params object[] args)
    {
        string s = T(key);
        if (args.Length > 0) s = string.Format(s, args);
        return Settings.Arabic ? Ar.Fix(s) : s;
    }
}
