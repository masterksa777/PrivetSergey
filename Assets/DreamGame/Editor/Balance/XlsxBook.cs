using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace DreamGame.Editor.Balance
{
    // Only the cell values and internal worksheet links used by the Google Sheets export.
    public sealed class XlsxBook
    {
        private static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private static readonly XNamespace Rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        private readonly Dictionary<string, Sheet> sheets = new Dictionary<string, Sheet>();

        public Sheet this[string name] => sheets.TryGetValue(name, out var sheet)
            ? sheet : throw new InvalidDataException($"«{name}»!A1 — лист отсутствует. Нужен лист «{name}».");

        public XlsxBook(string path)
        {
            using var zip = ZipFile.OpenRead(path);
            var targets = Read(zip, "xl/_rels/workbook.xml.rels").Root.Elements()
                .ToDictionary(e => (string)e.Attribute("Id"), e => (string)e.Attribute("Target"));
            var strings = zip.GetEntry("xl/sharedStrings.xml") == null ? Array.Empty<string>() :
                Read(zip, "xl/sharedStrings.xml").Root.Elements(Main + "si").Select(Text).ToArray();

            foreach (var tab in Read(zip, "xl/workbook.xml").Descendants(Main + "sheet"))
            {
                string name = (string)tab.Attribute("name");
                string target = targets[(string)tab.Attribute(Rel + "id")];
                var xml = Read(zip, target.StartsWith("/") ? target.Substring(1) : "xl/" + target);
                var sheet = new Sheet(name);
                sheets.Add(name, sheet);
                foreach (var cell in xml.Descendants(Main + "c"))
                {
                    string address = (string)cell.Attribute("r");
                    string value = (string)cell.Element(Main + "v");
                    if (cell.Element(Main + "f") != null && string.IsNullOrEmpty(value))
                        throw new InvalidDataException($"{name}!{address} — формула без вычисленного значения. Пересчитайте книгу перед выгрузкой.");
                    switch ((string)cell.Attribute("t"))
                    {
                        case "s":
                            if (!int.TryParse(value, out int index) || index < 0 || index >= strings.Length)
                                throw new InvalidDataException($"{name}!{address} — неверный индекс строки «{value}».");
                            value = strings[index];
                            break;
                        case "inlineStr": value = Text(cell); break;
                        case "b": value = value == "1" ? "TRUE" : "FALSE"; break;
                        case "e": throw new InvalidDataException($"{name}!{address} — ошибка формулы «{value}». Нужен результат.");
                    }
                    if (!string.IsNullOrWhiteSpace(value)) sheet.Cells.Add(address, Regex.Replace(value.Trim(), @"\s+", " "));
                }
                foreach (var link in xml.Descendants(Main + "hyperlink"))
                    sheet.Links[(string)link.Attribute("ref")] = (string)link.Attribute("location") ?? "";
            }
        }

        private static string Text(XElement element) =>
            string.Concat(element.Descendants(Main + "t").Select(t => t.Value));

        private static XDocument Read(ZipArchive zip, string name)
        {
            var entry = zip.GetEntry(name) ?? throw new InvalidDataException($"В XLSX отсутствует {name}.");
            using var input = entry.Open();
            using var reader = XmlReader.Create(input, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 16000000
            });
            return XDocument.Load(reader);
        }
    }

    public sealed class Sheet
    {
        private readonly string name;
        public readonly Dictionary<string, string> Cells = new Dictionary<string, string>();
        public readonly Dictionary<string, string> Links = new Dictionary<string, string>();

        public Sheet(string name) => this.name = name;
        public string Value(string address) => Cells.TryGetValue(address, out var value) ? value : "";

        public void Require(string address, bool valid, string rule)
        {
            if (valid) return;
            string actual = Value(address);
            if (Links.TryGetValue(address, out var link)) actual += " → " + link;
            throw new InvalidDataException($"{name}!{address} — получено «{(actual == "" ? "пусто" : actual)}». Ожидается {rule}.");
        }

        public string Column(string header)
        {
            var matches = Cells.Where(c => Regex.IsMatch(c.Key, @"^[A-Z]+1$") && c.Value == header).ToArray();
            Require(matches.Length > 1 ? matches[1].Key : "A1", matches.Length == 1, $"один заголовок «{header}» в первой строке");
            return matches[0].Key.TrimEnd('1');
        }

        public IEnumerable<int> Rows(int start = 2) => Cells.Keys
            .Select(key => int.Parse(Regex.Match(key, @"\d+$").Value, CultureInfo.InvariantCulture))
            .Where(i => i >= start).Distinct().OrderBy(i => i);

        public Dictionary<string, int> Index(string column, int start = 2)
        {
            var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (int row in Rows(start))
            {
                string address = column + row;
                string key = Value(address);
                Require(address, key != "" && !result.ContainsKey(key), "непустой уникальный ключ");
                result.Add(key, row);
            }
            return result;
        }

        public float Number(string address, bool positive = false, float max = float.MaxValue)
        {
            bool parsed = float.TryParse(Value(address).Replace(',', '.'), NumberStyles.Float,
                CultureInfo.InvariantCulture, out float value);
            Require(address, parsed && (positive ? value > 0 : value >= 0) && value <= max,
                max < float.MaxValue ? $"число от 0 до {max}" : positive ? "число больше нуля" : "неотрицательное число");
            return value;
        }

        public int Integer(string address, int min, int max = int.MaxValue)
        {
            bool parsed = decimal.TryParse(Value(address).Replace(',', '.'), NumberStyles.Float,
                CultureInfo.InvariantCulture, out var value);
            Require(address, parsed && value == decimal.Truncate(value) && value >= min && value <= max,
                $"целое число от {min} до {max}");
            return (int)value;
        }
    }
}
