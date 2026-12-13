package com.gestaooficina.notifications.receipt;

import com.gestaooficina.notifications.OficinaProperties;
import com.gestaooficina.notifications.messaging.ServiceOrderCompleted;
import java.awt.Color;
import java.io.ByteArrayOutputStream;
import org.openpdf.text.Document;
import org.openpdf.text.Element;
import org.openpdf.text.Font;
import org.openpdf.text.FontFactory;
import org.openpdf.text.PageSize;
import org.openpdf.text.Paragraph;
import org.openpdf.text.Phrase;
import org.openpdf.text.Rectangle;
import org.openpdf.text.pdf.PdfPCell;
import org.openpdf.text.pdf.PdfPTable;
import org.openpdf.text.pdf.PdfWriter;
import org.springframework.stereotype.Component;

@Component
public class ReceiptPdf {

    private static final Color INK = new Color(0x1f, 0x29, 0x37);
    private static final Color MUTED = new Color(0x6b, 0x72, 0x80);
    private static final Color LINE = new Color(0xe5, 0xe7, 0xeb);
    private static final Color HEADER = new Color(0xf3, 0xf4, 0xf6);

    private static final Font TITLE = FontFactory.getFont(FontFactory.HELVETICA_BOLD, 18, INK);
    private static final Font SUBTITLE = FontFactory.getFont(FontFactory.HELVETICA, 10, MUTED);
    private static final Font LABEL = FontFactory.getFont(FontFactory.HELVETICA_BOLD, 9, MUTED);
    private static final Font TEXT = FontFactory.getFont(FontFactory.HELVETICA, 10, INK);
    private static final Font STRONG = FontFactory.getFont(FontFactory.HELVETICA_BOLD, 10, INK);
    private static final Font TOTAL = FontFactory.getFont(FontFactory.HELVETICA_BOLD, 13, INK);

    private final OficinaProperties props;

    public ReceiptPdf(OficinaProperties props) {
        this.props = props;
    }

    public byte[] render(ServiceOrderCompleted order) {
        var out = new ByteArrayOutputStream();
        var document = new Document(PageSize.A4, 48, 48, 48, 48);
        PdfWriter.getInstance(document, out);
        document.addTitle("Recibo " + ReceiptFormat.orderNumber(order.number()));
        document.addAuthor(props.name());
        document.open();

        document.add(new Paragraph(props.name(), TITLE));
        document.add(new Paragraph("Recibo de serviço - %s - concluída em %s".formatted(
                ReceiptFormat.orderNumber(order.number()),
                ReceiptFormat.dateTime(order.completedAt(), props.timeZone())), SUBTITLE));
        document.add(spacer(14));

        document.add(details(order));
        document.add(spacer(16));

        if (!order.services().isEmpty()) {
            document.add(section("Serviços"));
            var services = table(new float[] {4, 1.4f}, "Descrição", "Valor");
            order.services().forEach(s -> {
                services.addCell(cell(s.description(), TEXT, Element.ALIGN_LEFT));
                services.addCell(cell(ReceiptFormat.money(s.price()), TEXT, Element.ALIGN_RIGHT));
            });
            document.add(services);
            document.add(spacer(12));
        }

        if (!order.parts().isEmpty()) {
            document.add(section("Peças"));
            var parts = table(new float[] {3, 0.8f, 1.3f, 1.4f}, "Peça", "Qtd.", "Unitário", "Subtotal");
            order.parts().forEach(p -> {
                parts.addCell(cell(p.name(), TEXT, Element.ALIGN_LEFT));
                parts.addCell(cell(String.valueOf(p.quantity()), TEXT, Element.ALIGN_RIGHT));
                parts.addCell(cell(ReceiptFormat.money(p.unitPrice()), TEXT, Element.ALIGN_RIGHT));
                parts.addCell(cell(ReceiptFormat.money(p.subtotal()), TEXT, Element.ALIGN_RIGHT));
            });
            document.add(parts);
            document.add(spacer(12));
        }

        var total = new Paragraph("Total: " + ReceiptFormat.money(order.total()), TOTAL);
        total.setAlignment(Element.ALIGN_RIGHT);
        document.add(total);
        document.add(spacer(28));
        document.add(new Paragraph("Obrigado pela confiança. Guarde este recibo para a garantia do serviço.", SUBTITLE));

        document.close();
        return out.toByteArray();
    }

    private static PdfPTable details(ServiceOrderCompleted order) {
        var table = new PdfPTable(2);
        table.setWidthPercentage(100);
        var customer = order.customer();
        var vehicle = order.vehicle();

        table.addCell(block("CLIENTE",
                customer.name(),
                ReceiptFormat.phone(customer.phone()),
                customer.hasEmail() ? customer.email() : null));
        table.addCell(block("VEÍCULO",
                "%s %s %d".formatted(vehicle.brand(), vehicle.model(), vehicle.year()),
                "Placa " + vehicle.plate(),
                null));
        return table;
    }

    private static PdfPCell block(String label, String first, String second, String third) {
        var cell = new PdfPCell();
        cell.setBorder(Rectangle.NO_BORDER);
        cell.setPaddingRight(12);
        cell.addElement(new Paragraph(label, LABEL));
        cell.addElement(new Paragraph(first, STRONG));
        cell.addElement(new Paragraph(second, TEXT));
        if (third != null) {
            cell.addElement(new Paragraph(third, TEXT));
        }
        return cell;
    }

    private static Paragraph section(String title) {
        var paragraph = new Paragraph(title, STRONG);
        paragraph.setSpacingAfter(6);
        return paragraph;
    }

    private static PdfPTable table(float[] widths, String... headers) {
        var table = new PdfPTable(widths);
        table.setWidthPercentage(100);
        table.setHeaderRows(1);
        for (var i = 0; i < headers.length; i++) {
            var header = cell(headers[i], LABEL, i == 0 ? Element.ALIGN_LEFT : Element.ALIGN_RIGHT);
            header.setBackgroundColor(HEADER);
            table.addCell(header);
        }
        return table;
    }

    private static PdfPCell cell(String text, Font font, int alignment) {
        var cell = new PdfPCell(new Phrase(text, font));
        cell.setHorizontalAlignment(alignment);
        cell.setBorder(Rectangle.BOTTOM);
        cell.setBorderColor(LINE);
        cell.setPadding(6);
        return cell;
    }

    private static Paragraph spacer(float height) {
        var paragraph = new Paragraph(" ");
        paragraph.setLeading(height);
        return paragraph;
    }
}
