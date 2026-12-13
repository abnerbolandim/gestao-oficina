package com.gestaooficina.notifications;

import com.gestaooficina.notifications.messaging.ServiceOrderCompleted;
import com.gestaooficina.notifications.messaging.ServiceOrderCompleted.Customer;
import com.gestaooficina.notifications.messaging.ServiceOrderCompleted.PartLine;
import com.gestaooficina.notifications.messaging.ServiceOrderCompleted.ServiceLine;
import com.gestaooficina.notifications.messaging.ServiceOrderCompleted.Vehicle;
import java.math.BigDecimal;
import java.nio.file.Path;
import java.time.Instant;
import java.time.ZoneId;
import java.util.List;
import java.util.UUID;

public final class Fixtures {

    private Fixtures() {
    }

    public static OficinaProperties props(Path receiptsDir) {
        return new OficinaProperties(
                "Oficina Modelo",
                "oficina.events",
                "service-order.completed",
                "notifications.receipts",
                "notifications.receipts.dlq",
                "recibos@oficina.dev",
                receiptsDir,
                ZoneId.of("America/Sao_Paulo"));
    }

    public static ServiceOrderCompleted order(String email) {
        return new ServiceOrderCompleted(
                UUID.randomUUID(),
                10,
                Instant.parse("2026-12-13T02:18:47Z"),
                new Customer("Paula Andrade", email, "19998765432"),
                new Vehicle("ABC1D23", "Fiat", "Uno", 2012),
                List.of(new ServiceLine("Mão de obra", new BigDecimal("80.00"))),
                List.of(new PartLine("Óleo 5W30 1L", 4, new BigDecimal("42.90"), new BigDecimal("171.60"))),
                new BigDecimal("251.60"));
    }
}
