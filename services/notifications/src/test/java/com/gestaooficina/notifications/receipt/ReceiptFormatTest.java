package com.gestaooficina.notifications.receipt;

import static org.assertj.core.api.Assertions.assertThat;

import java.math.BigDecimal;
import java.time.Instant;
import java.time.ZoneId;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

class ReceiptFormatTest {

    @Test
    void formats_money_in_reais() {
        assertThat(ReceiptFormat.money(new BigDecimal("1251.6"))).isEqualTo("R$ 1.251,60");
    }

    @Test
    void shows_brasilia_time() {
        var formatted = ReceiptFormat.dateTime(Instant.parse("2026-12-13T02:18:47Z"), ZoneId.of("America/Sao_Paulo"));

        assertThat(formatted).isEqualTo("12/12/2026 às 23:18");
    }

    @ParameterizedTest
    @CsvSource({
        "19998765432, (19) 99876-5432",
        "1933334444, (19) 3333-4444",
        "123, 123"
    })
    void formats_phone_numbers(String digits, String expected) {
        assertThat(ReceiptFormat.phone(digits)).isEqualTo(expected);
    }
}
