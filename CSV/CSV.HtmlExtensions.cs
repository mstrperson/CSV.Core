namespace Csv;

public static class CsvHtmlExtensions
{
    extension(CSV csv)
    {
        public string HtmlTable(string tableCssClass = "", string headerRowCssClass = "", string rowCssClass = "")
        {
            string html = string.Format("<table{0}>{2}<tr{1}>",
                string.IsNullOrEmpty(tableCssClass) ? "" : string.Format(" class=\"{0}\"", tableCssClass),
                string.IsNullOrEmpty(headerRowCssClass) ? "" : string.Format(" class=\"{0}\"", headerRowCssClass),
                string.IsNullOrEmpty(csv.Heading) ? "" : string.Format("<thead>{0}</thead>", csv.Heading));

            foreach (string header in csv.AllKeys)
            {
                html += string.Format("<th>{0}</th>", header);
            }

            html += "</tr>";

            foreach (Row row in csv)
            {
                html += string.Format("<tr{0}>", string.IsNullOrEmpty(rowCssClass) ? "" : string.Format(" class=\"{0}\"", rowCssClass));
                foreach (string header in csv.AllKeys)
                {
                    html += string.Format("<td>{0}</td>", row[header]);
                }
                html += "</tr>";
            }

            html += "</table>";
            return html;
        }
    }
}
