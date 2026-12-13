package com.gestaooficina.notifications.messaging;

import java.math.BigDecimal;
import java.time.Instant;
import java.util.List;
import java.util.UUID;

public record ServiceOrderCompleted(
        UUID orderId,
        int number,
        Instant completedAt,
        Customer customer,
        Vehicle vehicle,
        List<ServiceLine> services,
        List<PartLine> parts,
        BigDecimal total) {

    public ServiceOrderCompleted {
        services = services == null ? List.of() : List.copyOf(services);
        parts = parts == null ? List.of() : List.copyOf(parts);
    }

    public record Customer(String name, String email, String phone) {

        public boolean hasEmail() {
            return email != null && !email.isBlank();
        }
    }

    public record Vehicle(String plate, String brand, String model, int year) {
    }

    public record ServiceLine(String description, BigDecimal price) {
    }

    public record PartLine(String name, int quantity, BigDecimal unitPrice, BigDecimal subtotal) {
    }
}
