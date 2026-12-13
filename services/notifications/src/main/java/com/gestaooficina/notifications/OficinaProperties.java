package com.gestaooficina.notifications;

import java.nio.file.Path;
import java.time.ZoneId;
import org.springframework.boot.context.properties.ConfigurationProperties;

@ConfigurationProperties("oficina")
public record OficinaProperties(
        String name,
        String exchange,
        String routingKey,
        String queue,
        String deadLetterQueue,
        String mailFrom,
        Path receiptsDir,
        ZoneId timeZone) {
}
