package com.gestaooficina.notifications.receipt;

import static org.assertj.core.api.Assertions.assertThat;

import com.gestaooficina.notifications.Fixtures;
import java.nio.charset.StandardCharsets;
import java.nio.file.Path;
import org.junit.jupiter.api.Test;
import org.openpdf.text.pdf.PdfReader;
import org.openpdf.text.pdf.parser.PdfTextExtractor;

class ReceiptPdfTest {

    private final ReceiptPdf pdf = new ReceiptPdf(Fixtures.props(Path.of("unused")));

    @Test
    void renders_a_real_pdf() {
        var bytes = pdf.render(Fixtures.order("paula@email.com"));

        assertThat(new String(bytes, 0, 5, StandardCharsets.US_ASCII)).isEqualTo("%PDF-");
    }

    @Test
    void contains_the_order_customer_vehicle_and_total() throws Exception {
        var bytes = pdf.render(Fixtures.order("paula@email.com"));

        try (var reader = new PdfReader(bytes)) {
            var text = new PdfTextExtractor(reader).getTextFromPage(1);

            assertThat(reader.getNumberOfPages()).isEqualTo(1);
            assertThat(text)
                    .contains("OS #10")
                    .contains("Paula Andrade")
                    .contains("Placa ABC1D23")
                    .contains("Óleo 5W30 1L")
                    .contains("R$ 171,60")
                    .contains("Total: R$ 251,60");
        }
    }
}
