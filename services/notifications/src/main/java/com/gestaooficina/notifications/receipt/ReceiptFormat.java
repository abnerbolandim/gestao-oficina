package com.gestaooficina.notifications.receipt;

import java.math.BigDecimal;
import java.text.NumberFormat;
import java.time.Instant;
import java.time.ZoneId;
import java.time.format.DateTimeFormatter;
import java.util.Locale;

public final class ReceiptFormat {

    private static final Locale BRAZIL = Locale.of("pt", "BR");
    private static final DateTimeFormatter DATE_TIME = DateTimeFormatter.ofPattern("dd/MM/yyyy 'às' HH:mm", BRAZIL);

    private ReceiptFormat() {
    }

    public static String money(BigDecimal value) {
        return NumberFormat.getCurrencyInstance(BRAZIL).format(value).replace('\u00a0', ' ');
    }

    public static String dateTime(Instant instant, ZoneId zone) {
        return DATE_TIME.format(instant.atZone(zone));
    }

    public static String orderNumber(int number) {
        return "OS #%d".formatted(number);
    }

    public static String phone(String digits) {
        if (digits == null) {
            return "";
        }
        return switch (digits.length()) {
            case 11 -> "(%s) %s-%s".formatted(digits.substring(0, 2), digits.substring(2, 7), digits.substring(7));
            case 10 -> "(%s) %s-%s".formatted(digits.substring(0, 2), digits.substring(2, 6), digits.substring(6));
            default -> digits;
        };
    }
}
