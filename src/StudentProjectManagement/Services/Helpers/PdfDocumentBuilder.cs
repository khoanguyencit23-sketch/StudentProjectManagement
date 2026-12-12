using System.Text;
using StudentProjectManagement.DTOs.Statistics;
using StudentProjectManagement.DTOs.Defense;

namespace StudentProjectManagement.Services.Helpers;

public static class PdfDocumentBuilder
{
    public static byte[] BuildReport(
        DashboardStatsDto stats,
        IReadOnlyCollection<TopicSummaryDto> topics,
        IReadOnlyCollection<DefenseCommitteeDto> committees,
        string filters = "All records")
    {
        var content = new StringBuilder();

        // 1. Header Banner
        content.AppendLine("q");
        content.AppendLine("0.09 0.15 0.33 rg"); // Navy blue #172554
        content.AppendLine("40 750 515 55 re f"); // Header rectangle
        content.AppendLine("Q");

        // Header Text (White)
        content.AppendLine("BT");
        content.AppendLine("/F2 16 Tf");
        content.AppendLine("1 1 1 rg");
        content.AppendLine("55 782 Td (STUDENT PROJECT MANAGEMENT SYSTEM - CPMS) Tj");
        content.AppendLine("ET");

        content.AppendLine("BT");
        content.AppendLine("/F1 10 Tf");
        content.AppendLine("0.85 0.90 0.98 rg");
        content.AppendLine("55 765 Td (OFFICIAL CAPSTONE EVALUATION AND DEFENSE SUMMARY REPORT) Tj");
        content.AppendLine("ET");

        // Sub-meta
        content.AppendLine("BT");
        content.AppendLine("/F1 8 Tf");
        content.AppendLine("0.4 0.45 0.5 rg");
        content.AppendLine($"40 735 Td (Generated on: {DateTime.UtcNow:dd/MM/yyyy HH:mm} UTC  |  System Status: Active) Tj");
        content.AppendLine("ET");

        // Horizontal line
        content.AppendLine("0.85 0.88 0.92 RG 1 w 40 725 m 555 725 l S");

        // Export filters are included so the PDF records the scope used to generate it.
        var sanitizedFilters = SanitizeText(filters, 90);
        content.AppendLine("BT /F1 8 Tf 0.35 0.4 0.5 rg");
        content.AppendLine($"40 712 Td (Filters: {sanitizedFilters}) Tj");
        content.AppendLine("ET");

        // 2. Statistics KPI Summary (4 metric boxes)
        float kpiY = 665;
        // Box 1: Students & Lecturers
        DrawMetricBox(content, 40, kpiY, 120, 50, "PEOPLE", $"{stats.TotalStudents} Students / {stats.TotalLecturers} Lecturers");
        // Box 2: Topics
        DrawMetricBox(content, 170, kpiY, 120, 50, "TOPICS", $"{stats.TotalTopics} Total ({stats.AssignedTopics} Assigned)");
        // Box 3: Submissions
        DrawMetricBox(content, 300, kpiY, 120, 50, "SUBMISSIONS", $"{stats.TotalSubmissions} Submitted / {stats.TotalMilestones} Milestones");
        // Box 4: Average Grade
        DrawMetricBox(content, 430, kpiY, 125, 50, "AVERAGE GRADE", stats.AverageGrade > 0 ? $"{stats.AverageGrade:0.00} / 10" : "N/A");

        // 3. Section Title: Capstone Topics Evaluation
        float tableTopY = 640;
        content.AppendLine("BT");
        content.AppendLine("/F2 12 Tf");
        content.AppendLine("0.1 0.15 0.25 rg");
        content.AppendLine($"40 {tableTopY} Td (1. Capstone Project Topics & Grading Overview) Tj");
        content.AppendLine("ET");

        // Table Header
        float rowY = tableTopY - 20;
        content.AppendLine("q 0.93 0.95 0.98 rg 40 " + (rowY - 4) + " 515 18 re f Q");
        content.AppendLine("0.8 0.85 0.9 RG 0.5 w 40 " + (rowY - 4) + " 515 18 re S");

        content.AppendLine("BT /F2 8 Tf 0.2 0.25 0.35 rg");
        content.AppendLine($"45 {rowY} Td (No.) Tj");
        content.AppendLine($"70 {rowY} Td (Topic Title) Tj");
        content.AppendLine($"260 {rowY} Td (Supervisor) Tj");
        content.AppendLine($"370 {rowY} Td (Slots) Tj");
        content.AppendLine($"415 {rowY} Td (Milestones) Tj");
        content.AppendLine($"480 {rowY} Td (Avg Grade) Tj");
        content.AppendLine("ET");

        int index = 1;
        rowY -= 18;

        foreach (var t in topics.Take(12))
        {
            var title = SanitizeText(t.TopicTitle, 35);
            var supervisor = SanitizeText(t.SupervisorName, 22);
            var slots = $"{t.CurrentSlots}/{t.MaxSlots}";
            var progress = $"{t.CompletedMilestones}/{t.MilestoneCount}";
            var gradeStr = t.AverageGrade.HasValue ? $"{t.AverageGrade.Value:0.00}" : "Pending";

            content.AppendLine("0.9 0.92 0.95 RG 0.5 w 40 " + (rowY - 4) + " m 555 " + (rowY - 4) + " l S");

            content.AppendLine("BT /F1 8 Tf 0.2 0.25 0.3 rg");
            content.AppendLine($"45 {rowY} Td ({index++}) Tj");
            content.AppendLine($"70 {rowY} Td ({title}) Tj");
            content.AppendLine($"260 {rowY} Td ({supervisor}) Tj");
            content.AppendLine($"370 {rowY} Td ({slots}) Tj");
            content.AppendLine($"415 {rowY} Td ({progress}) Tj");
            content.AppendLine($"480 {rowY} Td ({gradeStr}) Tj");
            content.AppendLine("ET");

            rowY -= 16;
        }

        // 4. Section: Defense Schedule Summary
        float defenseSectionY = rowY - 15;
        if (defenseSectionY > 150)
        {
            content.AppendLine("BT");
            content.AppendLine("/F2 12 Tf");
            content.AppendLine("0.1 0.15 0.25 rg");
            content.AppendLine($"40 {defenseSectionY} Td (2. Defense Committees & Council Schedules) Tj");
            content.AppendLine("ET");

            float defRowY = defenseSectionY - 20;
            content.AppendLine("q 0.93 0.95 0.98 rg 40 " + (defRowY - 4) + " 515 18 re f Q");
            content.AppendLine("0.8 0.85 0.9 RG 0.5 w 40 " + (defRowY - 4) + " 515 18 re S");

            content.AppendLine("BT /F2 8 Tf 0.2 0.25 0.35 rg");
            content.AppendLine($"45 {defRowY} Td (Council Name) Tj");
            content.AppendLine($"220 {defRowY} Td (Defense Date) Tj");
            content.AppendLine($"320 {defRowY} Td (Location / Room) Tj");
            content.AppendLine($"440 {defRowY} Td (Scheduled Slots) Tj");
            content.AppendLine("ET");

            defRowY -= 16;
            foreach (var c in committees.Take(6))
            {
                var name = SanitizeText(c.Name, 32);
                var dateStr = c.DefenseDate.ToString("dd/MM/yyyy");
                var location = SanitizeText(c.Location ?? "TBA", 20);
                var slotsCount = $"{c.Slots?.Count ?? 0} Presentation(s)";

                content.AppendLine("0.9 0.92 0.95 RG 0.5 w 40 " + (defRowY - 4) + " m 555 " + (defRowY - 4) + " l S");

                content.AppendLine("BT /F1 8 Tf 0.2 0.25 0.3 rg");
                content.AppendLine($"45 {defRowY} Td ({name}) Tj");
                content.AppendLine($"220 {defRowY} Td ({dateStr}) Tj");
                content.AppendLine($"320 {defRowY} Td ({location}) Tj");
                content.AppendLine($"440 {defRowY} Td ({slotsCount}) Tj");
                content.AppendLine("ET");

                defRowY -= 15;
            }
        }

        // Footer
        content.AppendLine("0.85 0.88 0.92 RG 1 w 40 45 m 555 45 l S");
        content.AppendLine("BT /F1 8 Tf 0.5 0.55 0.6 rg 40 32 Td (Capstone Project Management System  -  Official Academic Record  -  Page 1 of 1) Tj ET");

        var streamBytes = Encoding.ASCII.GetBytes(content.ToString());

        // Assemble standard PDF 1.4 binary
        var pdf = new MemoryStream();
        var writer = new StreamWriter(pdf, Encoding.ASCII);

        var offsets = new List<long>();

        writer.Write("%PDF-1.4\n%\xE2\xE3\xCF\xD3\n");
        writer.Flush();

        // 1 0 obj: Catalog
        offsets.Add(pdf.Position);
        writer.Write("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        writer.Flush();

        // 2 0 obj: Pages
        offsets.Add(pdf.Position);
        writer.Write("2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n");
        writer.Flush();

        // 3 0 obj: Page (A4: 595.28 x 841.89)
        offsets.Add(pdf.Position);
        writer.Write("3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595.28 841.89] /Resources << /Font << /F1 4 0 R /F2 5 0 R >> >> /Contents 6 0 R >>\nendobj\n");
        writer.Flush();

        // 4 0 obj: Font Helvetica
        offsets.Add(pdf.Position);
        writer.Write("4 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\nendobj\n");
        writer.Flush();

        // 5 0 obj: Font Helvetica-Bold
        offsets.Add(pdf.Position);
        writer.Write("5 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>\nendobj\n");
        writer.Flush();

        // 6 0 obj: Content Stream
        offsets.Add(pdf.Position);
        writer.Write($"6 0 obj\n<< /Length {streamBytes.Length} >>\nstream\n");
        writer.Flush();
        pdf.Write(streamBytes, 0, streamBytes.Length);
        writer.Write("\nendstream\nendobj\n");
        writer.Flush();

        // xref table
        var xrefPosition = pdf.Position;
        writer.Write($"xref\n0 {offsets.Count + 1}\n");
        writer.Write("0000000000 65535 f \n");
        foreach (var off in offsets)
        {
            writer.Write($"{off:D10} 00000 n \n");
        }

        // trailer
        writer.Write($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\n");
        writer.Write($"startxref\n{xrefPosition}\n%%EOF\n");
        writer.Flush();

        return pdf.ToArray();
    }

    private static void DrawMetricBox(StringBuilder sb, float x, float y, float w, float h, string label, string value)
    {
        sb.AppendLine($"q 0.96 0.97 0.99 rg {x} {y} {w} {h} re f Q");
        sb.AppendLine($"0.85 0.88 0.92 RG 0.5 w {x} {y} {w} {h} re S");

        sb.AppendLine("BT /F2 7 Tf 0.4 0.45 0.55 rg");
        sb.AppendLine($"{x + 8} {y + h - 14} Td ({label}) Tj");
        sb.AppendLine("ET");

        var val = SanitizeText(value, 20);
        sb.AppendLine("BT /F2 9 Tf 0.1 0.25 0.6 rg");
        sb.AppendLine($"{x + 8} {y + 12} Td ({val}) Tj");
        sb.AppendLine("ET");
    }

    private static string SanitizeText(string text, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(text)) return "—";
        var clean = new StringBuilder();
        foreach (var c in text)
        {
            if (c >= 32 && c <= 126 && c != '(' && c != ')' && c != '\\')
                clean.Append(c);
            else if (c == '(' || c == ')')
                clean.Append('\\').Append(c);
            else if (c > 126)
            {
                // Simple ASCII transliteration for Vietnamese/accents
                clean.Append(RemoveDiacritics(c));
            }
        }
        var res = clean.ToString();
        if (res.Length > maxLength)
            return res.Substring(0, maxLength - 2) + "..";
        return res;
    }

    private static char RemoveDiacritics(char c)
    {
        string vietnamese = "àáạảãâầấậẩẫăằắặẳẵèéẹẻẽêềếệểễìíịỉĩòóọỏõôồốộổỗơờớợởỡùúụủũưừứựửữỳýỵỷỹđÀÁẠẢÃÂẦẤẬẨẪĂẰẮẶẲẴÈÉẸẺẼÊỀẾỆỂỄÌÍỊỈĨÒÓỌỎÕÔỒỐỘỔỖƠỜỚỢỞỠÙÚỤỦŨƯỪỨỰỬỮỲÝỴỶỸĐ";
        string ascii = "aaaaaaaaaaaaaaaaaeeeeeeeeeeeiiiiiooooooooooooooooouuuuuuuuuuuyyyyydAAAAAAAAAAAAAAAAAEEEEEEEEEEEIIIIIOOOOOOOOOOOOOOOOOUUUUUUUUUUUYYYYYD";
        int idx = vietnamese.IndexOf(c);
        return idx >= 0 ? ascii[idx] : ' ';
    }
}
