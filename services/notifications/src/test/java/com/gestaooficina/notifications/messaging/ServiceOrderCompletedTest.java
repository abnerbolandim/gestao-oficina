package com.gestaooficina.notifications.messaging;

import static org.assertj.core.api.Assertions.assertThat;

import java.math.BigDecimal;
import java.nio.charset.StandardCharsets;
import java.time.Instant;
import org.junit.jupiter.api.Test;

class ServiceOrderCompletedTest {

    private static final String PAYLOAD = """
            {
              "orderId": "01a26d3e-7c1b-7d2f-bfa9-91f8c0f21716",
              "number": 10,
              "completedAt": "2026-12-13T02:18:47.1234567Z",
              "customer": { "name": "Maria S. Souza", "email": null, "phone": "1933334444" },
              "vehicle": { "plate": "ABC1D23", "brand": "Fiat", "model": "Uno", "year": 2012 },
              "services": [ { "description": "Alinhamento", "price": 90 } ],
              "parts": [],
              "total": 90,
              "addedLater": "ignored"
            }
            """;

    @Test
    void reads_the_event_the_api_publishes() {
        var event = ServiceOrderCompletedListener.JSON.readValue(
                PAYLOAD.getBytes(StandardCharsets.UTF_8), ServiceOrderCompleted.class);

        assertThat(event.number()).isEqualTo(10);
        assertThat(event.completedAt()).isEqualTo(Instant.parse("2026-12-13T02:18:47.1234567Z"));
        assertThat(event.customer().hasEmail()).isFalse();
        assertThat(event.vehicle().plate()).isEqualTo("ABC1D23");
        assertThat(event.services()).hasSize(1);
        assertThat(event.parts()).isEmpty();
        assertThat(event.total()).isEqualByComparingTo(new BigDecimal("90"));
    }
}
