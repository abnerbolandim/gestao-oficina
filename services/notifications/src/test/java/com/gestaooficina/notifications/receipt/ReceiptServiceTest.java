package com.gestaooficina.notifications.receipt;

import static org.assertj.core.api.Assertions.assertThat;
import static org.assertj.core.api.Assertions.assertThatThrownBy;

import com.gestaooficina.notifications.Fixtures;
import com.gestaooficina.notifications.messaging.ServiceOrderCompleted;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.ArrayList;
import java.util.List;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

class ReceiptServiceTest {

    @TempDir
    Path receiptsDir;

    private final List<Integer> sent = new ArrayList<>();
    private boolean mailDown;
    private ReceiptService service;

    @BeforeEach
    void setUp() {
        var props = Fixtures.props(receiptsDir);
        ReceiptMailer mailer = (ServiceOrderCompleted order, byte[] pdf) -> {
            if (mailDown) {
                throw new IllegalStateException("SMTP fora do ar");
            }
            sent.add(order.number());
        };
        service = new ReceiptService(new ReceiptPdf(props), mailer, new ReceiptFiles(props));
    }

    @Test
    void emails_and_keeps_the_receipt() {
        var outcome = service.handle(Fixtures.order("paula@email.com"));

        assertThat(outcome).isEqualTo(ReceiptService.Outcome.EMAILED);
        assertThat(sent).containsExactly(10);
        assertThat(receiptsDir.resolve("recibo-os-000010.pdf")).exists();
    }

    @Test
    void same_message_twice_sends_only_one_email() {
        var order = Fixtures.order("paula@email.com");

        service.handle(order);
        var second = service.handle(order);

        assertThat(second).isEqualTo(ReceiptService.Outcome.ALREADY_DONE);
        assertThat(sent).containsExactly(10);
    }

    @Test
    void customer_without_email_still_gets_a_saved_receipt() {
        var outcome = service.handle(Fixtures.order(null));

        assertThat(outcome).isEqualTo(ReceiptService.Outcome.SAVED_ONLY);
        assertThat(sent).isEmpty();
        assertThat(receiptsDir.resolve("recibo-os-000010.pdf")).exists();
    }

    @Test
    void when_mail_fails_nothing_is_saved_so_the_retry_can_try_again() throws Exception {
        mailDown = true;

        assertThatThrownBy(() -> service.handle(Fixtures.order("paula@email.com")))
                .isInstanceOf(IllegalStateException.class);

        try (var files = Files.list(receiptsDir)) {
            assertThat(files).isEmpty();
        }

        mailDown = false;
        assertThat(service.handle(Fixtures.order("paula@email.com"))).isEqualTo(ReceiptService.Outcome.EMAILED);
    }
}
