using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Zizukuru.Core;

/// <summary>语言模式：真实语言 14 种 + 反转 / 字码 / 各进制 / 随机，共 28 种，和桌面端 2.4.3 一致。</summary>
public enum LangMode
{
    Zh, En, Ja, Ko, Ru, Es, Fr, De, Pt, It, Nl, Pl, Ar, Th, Vi,
    Rev, Zk, Oct, Bin, B4, Un, Hex, B20, B23, B28, B62, B67, Rand,
}

/// <summary>
/// 界面文字的语言 / 特殊显示。桌面端用 L.T() 逐条替换控件文本，这里同一套规则搬到 iOS：
/// 真实语言走翻译表，进制 / 反转 / 字码 / 随机走编码，没有翻译的文案退回「文字系统映射」，
/// 保证任何模式下界面都变成一套全新文字，而不是留着一堆中文。
/// </summary>
public static class Lang
{
    public static LangMode Mode = LangMode.Zh;

    public static readonly LangMode[] All = (LangMode[])Enum.GetValues(typeof(LangMode));

    private static readonly string[] Codes =
    {
        "zh", "en", "ja", "ko", "ru", "es", "fr", "de", "pt", "it", "nl", "pl", "ar", "th", "vi",
        "rev", "zk", "oct", "bin", "b4", "u1", "hex", "b20", "b23", "b28", "b62", "b67", "rand",
    };

    private static readonly string[] Names =
    {
        "中文", "English", "日本語", "한국어", "Русский", "Español", "Français", "Deutsch",
        "Português", "Italiano", "Nederlands", "Polski", "العربية", "ไทย", "Tiếng Việt",
        "反转", "字码", "八进制", "二进制", "四进制", "一进制", "十六进制",
        "20进制", "23进制", "28进制", "62进制", "67进制", "随机",
    };

    public static string Code(LangMode m) => Codes[(int)m];

    public static string Label(LangMode m) => Names[(int)m];

    public static LangMode FromCode(string code)
    {
        if (!string.IsNullOrEmpty(code))
        {
            string c = code.Trim().ToLowerInvariant();
            for (int i = 0; i < Codes.Length; i++)
                if (Codes[i] == c) return (LangMode)i;
        }
        return LangMode.Zh;
    }

    public static bool IsLang(LangMode m) => m <= LangMode.Vi;

    // ---------------- 翻译表：zh 原文 → en,ja,ko,ru,es,fr,de,pt,it,nl,pl,ar,th,vi ----------------

    private static readonly Dictionary<string, string[]> Tbl = new Dictionary<string, string[]>
    {
        ["造字器"] = new[] { "Zizukuru", "造字器", "조자기", "Словолитня", "Creador", "Créateur", "Schöpfer", "Criador", "Creatore", "Maker", "Twórca", "صانع الحروف", "ผู้สร้างอักษร", "Người tạo chữ" },
        ["选择"] = new[] { "Select", "選択", "선택", "Выбрать", "Seleccionar", "Sélectionner", "Auswählen", "Selecionar", "Seleziona", "Selecteren", "Wybierz", "تحديد", "เลือก", "Chọn" },
        ["裁剪"] = new[] { "Crop", "切り取り", "자르기", "Обрезать", "Recortar", "Découper", "Zuschneiden", "Recortar", "Ritaglia", "Bijsnijden", "Przytnij", "قص", "ตัด", "Cắt" },
        ["左右翻转"] = new[] { "Flip H", "左右反転", "좌우 반전", "Отразить ↕", "Voltear H", "Retourner H", "Horizontal", "Virar H", "Capovolgi H", "Horizontaal", "Odbij w poziomie", "قلب أفقي", "พลิกแนวนอน", "Lật ngang" },
        ["上下翻转"] = new[] { "Flip V", "上下反転", "상하 반전", "Отразить ↔", "Voltear V", "Retourner V", "Vertikal", "Virar V", "Capovolgi V", "Verticaal", "Odbij w pionie", "قلب عمودي", "พลิกแนวตั้ง", "Lật dọc" },
        ["调色"] = new[] { "Color", "色", "색상", "Цвет", "Color", "Couleur", "Farbe", "Cor", "Colore", "Kleur", "Kolor", "لون", "สี", "Màu" },
        ["删除"] = new[] { "Delete", "削除", "삭제", "Удалить", "Borrar", "Supprimer", "Löschen", "Excluir", "Elimina", "Verwijderen", "Usuń", "حذف", "ลบ", "Xóa" },
        ["清除"] = new[] { "Clear", "クリア", "지우기", "Очистить", "Limpiar", "Effacer", "Leeren", "Limpar", "Pulisci", "Wissen", "Wyczyść", "مسح", "ล้าง", "Dọn sạch" },
        ["撤销"] = new[] { "Undo", "元に戻す", "실행 취소", "Отменить", "Deshacer", "Annuler", "Rückgängig", "Desfazer", "Annulla", "Ongedaan", "Cofnij", "تراجع", "เลิกทำ", "Hoàn tác" },
        ["重做"] = new[] { "Redo", "やり直し", "다시 실행", "Повторить", "Rehacer", "Rétablir", "Wiederholen", "Refazer", "Ripeti", "Opnieuw", "Ponów", "إعادة", "ทำซ้ำ", "Làm lại" },
        ["导出"] = new[] { "Export", "書き出し", "내보내기", "Экспорт", "Exportar", "Exporter", "Exportieren", "Exportar", "Esporta", "Exporteren", "Eksportuj", "تصدير", "ส่งออก", "Xuất" },
        ["设置"] = new[] { "Settings", "設定", "설정", "Настройки", "Ajustes", "Réglages", "Einstellungen", "Ajustes", "Impostazioni", "Instellingen", "Ustawienia", "إعدادات", "ตั้งค่า", "Cài đặt" },
        ["字码"] = new[] { "Code", "字コード", "자코드", "Код", "Código", "Code", "Code", "Código", "Codice", "Code", "Kod", "رمز", "รหัสอักษร", "Mã chữ" },
        ["字体"] = new[] { "Font", "フォント", "글꼴", "Шрифт", "Fuente", "Police", "Schrift", "Fonte", "Carattere", "Lettertype", "Czcionka", "خط", "ฟอนต์", "Phông chữ" },
        ["语言"] = new[] { "Language", "言語", "언어", "Язык", "Idioma", "Langue", "Sprache", "Idioma", "Lingua", "Taal", "Język", "لغة", "ภาษา", "Ngôn ngữ" },
        ["搜索"] = new[] { "Search", "検索", "검색", "Поиск", "Buscar", "Rechercher", "Suchen", "Pesquisar", "Cerca", "Zoeken", "Szukaj", "بحث", "ค้นหา", "Tìm" },
        ["添加"] = new[] { "Add", "追加", "추가", "Добавить", "Añadir", "Ajouter", "Hinzufügen", "Adicionar", "Aggiungi", "Toevoegen", "Dodaj", "إضافة", "เพิ่ม", "Thêm" },
        ["确定"] = new[] { "OK", "決定", "확인", "ОК", "OK", "OK", "OK", "OK", "OK", "OK", "OK", "موافق", "ตกลง", "OK" },
        ["取消"] = new[] { "Cancel", "キャンセル", "취소", "Отмена", "Cancelar", "Annuler", "Abbrechen", "Cancelar", "Annulla", "Annuleren", "Anuluj", "إلغاء", "ยกเลิก", "Hủy" },
        ["描边"] = new[] { "Outline", "縁取り", "외곽선", "Обводка", "Contorno", "Contour", "Kontur", "Contorno", "Contorno", "Omtrek", "Obrys", "حدود", "ขอบ", "Viền" },
        ["部件"] = new[] { "Part", "部品", "부품", "Деталь", "Pieza", "Élément", "Teil", "Peça", "Parte", "Onderdeel", "Część", "جزء", "ชิ้นส่วน", "Bộ phận" },
        ["多选"] = new[] { "Multi", "複数", "다중", "Мульти", "Múltiple", "Multiple", "Mehrfach", "Múltiplo", "Multiplo", "Meervoudig", "Wielokrotny", "متعدد", "หลายชิ้น", "Nhiều" },
        ["全选"] = new[] { "All", "全選択", "전체 선택", "Все", "Todo", "Tout", "Alle", "Tudo", "Tutto", "Alles", "Wszystko", "الكل", "ทั้งหมด", "Tất cả" },
        ["保存"] = new[] { "Save", "保存", "저장", "Сохранить", "Guardar", "Enregistrer", "Speichern", "Salvar", "Salva", "Bewaren", "Zapisz", "حفظ", "บันทึก", "Lưu" },
        ["分享"] = new[] { "Share", "共有", "공유", "Поделиться", "Compartir", "Partager", "Teilen", "Compartilhar", "Condividi", "Delen", "Udostępnij", "مشاركة", "แชร์", "Chia sẻ" },
        ["图片"] = new[] { "Image", "画像", "이미지", "Картинка", "Imagen", "Image", "Bild", "Imagem", "Immagine", "Afbeelding", "Obraz", "صورة", "รูปภาพ", "Ảnh" },
        ["相册"] = new[] { "Photos", "写真", "사진", "Фото", "Fotos", "Photos", "Fotos", "Fotos", "Foto", "Foto's", "Zdjęcia", "الصور", "รูปภาพ", "Ảnh" },
        ["已存到相册"] = new[] { "Saved to Photos", "写真に保存しました", "사진에 저장됨", "Сохранено в Фото", "Guardado en Fotos", "Enregistré dans Photos", "In Fotos gesichert", "Salvo em Fotos", "Salvato in Foto", "Opgeslagen in Foto's", "Zapisano w Zdjęciach", "تم الحفظ في الصور", "บันทึกในรูปภาพแล้ว", "Đã lưu vào Ảnh" },
        ["已复制"] = new[] { "Copied", "コピーしました", "복사됨", "Скопировано", "Copiado", "Copié", "Kopiert", "Copiado", "Copiato", "Gekopieerd", "Skopiowano", "تم النسخ", "คัดลอกแล้ว", "Đã sao chép" },
        ["导入"] = new[] { "Import", "読み込み", "가져오기", "Импорт", "Importar", "Importer", "Importieren", "Importar", "Importa", "Importeren", "Importuj", "استيراد", "นำเข้า", "Nhập" },
        ["默认"] = new[] { "Default", "既定", "기본", "По умолчанию", "Predet.", "Défaut", "Standard", "Padrão", "Predef.", "Standaard", "Domyślny", "افتراضي", "ค่าเริ่มต้น", "Mặc định" },
        ["跟随全局"] = new[] { "Global", "全体に従う", "전체 따름", "Как у всех", "Global", "Global", "Global", "Global", "Globale", "Globaal", "Globalny", "عام", "ตามทั้งหมด", "Theo chung" },
        ["无部件"] = new[] { "No parts", "部品なし", "부품 없음", "Нет деталей", "Sin piezas", "Aucun élément", "Keine Teile", "Sem peças", "Nessuna parte", "Geen onderdelen", "Brak części", "لا أجزاء", "ไม่มีชิ้นส่วน", "Không có bộ phận" },
        ["已选"] = new[] { "Selected", "選択中", "선택됨", "Выбрано", "Selecc.", "Sélection", "Gewählt", "Selecion.", "Selez.", "Gekozen", "Wybrano", "محدد", "เลือกแล้ว", "Đã chọn" },
    };

    private const string LatinChars =
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyzÁÉÍÓÚÄÖÜÇÑáéíóúäöüçñ";

    private const string KanaChars = "ぁあぃいぅうぇえぉおかがきぎくぐけげこごさざしじすずせぜそぞただちぢっつづてでとどなにぬねのはばぱひびぴふぶぷへべぺほぼぽまみむめもゃやゅゆょよらりるれろゎわゐゑをんゔ";

    private const string HangulChars = "가나다라마바사아자차카타파하거너더러머버서어저처커터퍼허고노도로모보소오조초코토포호구누두루무부수우주추쿠투푸후기니디리미비시이지치키티피히";

    private const string CyrChars = "АБВГДЕЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдежзийклмнопрстуфхцчшщъыьэюя";

    private const string ArabChars = "ابتثجحخدذرزسشصضطظعغفقكلمنهوي";

    private const string ThaiChars = "กขฃคฅฆงจฉชซฌญฎฏฐฑฒณดตถทธนบปผฝพฟภมยรลวศษสหฬอฮ";

    private static string ScriptAlphabet(LangMode m)
    {
        switch (m)
        {
            case LangMode.En:
            case LangMode.Es:
            case LangMode.Fr:
            case LangMode.De:
            case LangMode.Pt:
            case LangMode.It:
            case LangMode.Nl:
            case LangMode.Pl:
                return LatinChars;
            case LangMode.Ja: return KanaChars;
            case LangMode.Ko: return HangulChars;
            case LangMode.Ru: return CyrChars;
            case LangMode.Ar: return ArabChars;
            case LangMode.Th: return ThaiChars;
            case LangMode.Vi: return LatinChars;
            default: return null;
        }
    }

    /// <summary>翻译表里没有的文案：把汉字按码点铺到目标文字的字符集上，保证「全新文字」。</summary>
    private static string ScriptMap(string text, LangMode m)
    {
        string alpha = ScriptAlphabet(m);
        if (string.IsNullOrEmpty(alpha)) return text;

        var sb = new StringBuilder(text.Length);
        int k = 0;
        foreach (char c in text)
        {
            if (c == '\n' || c == ' ') { sb.Append(c); continue; }
            int idx = (c * 31 + k++ * 7) % alpha.Length;
            sb.Append(alpha[idx]);
        }
        return sb.ToString();
    }

    /// <summary>把一段中文界面文案转成当前语言模式的显示文字。</summary>
    public static string T(string zh)
    {
        if (string.IsNullOrEmpty(zh)) return zh;
        if (Mode == LangMode.Zh) return zh;

        if (IsLang(Mode))
        {
            if (Tbl.TryGetValue(zh, out var row))
            {
                int i = (int)Mode - 1;
                if (i >= 0 && i < row.Length && !string.IsNullOrEmpty(row[i])) return row[i];
            }
            return ScriptMap(zh, Mode);
        }

        switch (Mode)
        {
            case LangMode.Rev: return Reverse(zh);
            case LangMode.Zk: return "ZK1~" + ZCode.EncodeText(zh);
            case LangMode.Oct: return ZCode.EncodeRadix(zh, 8, "OCT~", 6);
            case LangMode.Bin: return ZCode.EncodeRadix(zh, 2, "BIN~", 16);
            case LangMode.B4: return ZCode.EncodeRadix(zh, 4, "B4~~", 8);
            case LangMode.Un: return ZCode.EncodeUnary(zh);
            case LangMode.Hex: return ZCode.EncodeRadix(zh, 16, "HEX~", 4);
            case LangMode.B20: return ZCode.EncodeRadix(zh, 20, "B20~", 4);
            case LangMode.B23: return ZCode.EncodeRadix(zh, 23, "B23~", 4);
            case LangMode.B28: return ZCode.EncodeRadix(zh, 28, "B28~", 4);
            case LangMode.B62: return ZCode.EncodeRadix(zh, 62, "B62~", 3);
            case LangMode.B67: return ZCode.EncodeRadix(zh, 67, "B67~", 3);
            case LangMode.Rand: return ZCode.EncodeRandom(zh);
        }
        return zh;
    }

    private static string Reverse(string s)
    {
        var arr = s.ToCharArray();
        Array.Reverse(arr);
        return new string(arr);
    }

    // ---------------- 语言模式 → 部件的语言标记（字码里带出去） ----------------

    public static string TagFor(LangMode m) => Code(m);

    public static string DisplayText(string text, LangMode m)
    {
        if (string.IsNullOrEmpty(text)) return text;
        var saved = Mode;
        Mode = m;
        try { return T(text); }
        finally { Mode = saved; }
    }

    public static string Format(float f) => f.ToString("0.##", CultureInfo.InvariantCulture);
}
