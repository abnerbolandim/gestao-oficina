package com.gestaooficina.notifications.receipt;

import com.gestaooficina.notifications.OficinaProperties;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.StandardCopyOption;
import org.springframework.stereotype.Component;

@Component
public class ReceiptFiles {

    private final Path directory;

    public ReceiptFiles(OficinaProperties props) {
        this.directory = props.receiptsDir();
    }

    public static String fileName(int orderNumber) {
        return "recibo-os-%06d.pdf".formatted(orderNumber);
    }

    public boolean exists(int orderNumber) {
        return Files.exists(directory.resolve(fileName(orderNumber)));
    }

    public Path save(int orderNumber, byte[] pdf) {
        try {
            Files.createDirectories(directory);
            var target = directory.resolve(fileName(orderNumber));
            var temporary = Files.createTempFile(directory, "recibo-", ".tmp");
            Files.write(temporary, pdf);
            return Files.move(temporary, target, StandardCopyOption.REPLACE_EXISTING, StandardCopyOption.ATOMIC_MOVE);
        } catch (IOException e) {
            throw new UncheckedIOException(e);
        }
    }
}
