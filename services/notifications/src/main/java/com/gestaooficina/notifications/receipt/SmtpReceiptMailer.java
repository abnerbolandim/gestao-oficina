package com.gestaooficina.notifications.receipt;

import com.gestaooficina.notifications.OficinaProperties;
import com.gestaooficina.notifications.messaging.ServiceOrderCompleted;
import jakarta.mail.MessagingException;
import java.io.UnsupportedEncodingException;
import java.nio.charset.StandardCharsets;
import org.springframework.core.io.ByteArrayResource;
import org.springframework.mail.MailSendException;
import org.springframework.mail.javamail.JavaMailSender;
import org.springframework.mail.javamail.MimeMessageHelper;
import org.springframework.stereotype.Component;

@Component
public class SmtpReceiptMailer implements ReceiptMailer {

    private final JavaMailSender sender;
    private final OficinaProperties props;

    public SmtpReceiptMailer(JavaMailSender sender, OficinaProperties props) {
        this.sender = sender;
        this.props = props;
    }

    @Override
    public void send(ServiceOrderCompleted order, byte[] pdf) {
        var message = sender.createMimeMessage();
        try {
            var helper = new MimeMessageHelper(message, true, StandardCharsets.UTF_8.name());
            helper.setFrom(props.mailFrom(), props.name());
            helper.setTo(order.customer().email());
            helper.setSubject("Seu carro está pronto! Recibo da %s".formatted(ReceiptFormat.orderNumber(order.number())));
            helper.setText(plainText(order), html(order));
            helper.addAttachment(ReceiptFiles.fileName(order.number()), new ByteArrayResource(pdf), "application/pdf");
        } catch (MessagingException | UnsupportedEncodingException e) {
            throw new MailSendException("Não foi possível montar o e-mail da OS #" + order.number(), e);
        }
        sender.send(message);
    }

    private String plainText(ServiceOrderCompleted order) {
        return """
                Olá, %s!

                O serviço no seu %s %s (placa %s) foi concluído.
                Total: %s

                O recibo está em anexo.
                %s
                """.formatted(
                order.customer().name(),
                order.vehicle().brand(),
                order.vehicle().model(),
                order.vehicle().plate(),
                ReceiptFormat.money(order.total()),
                props.name());
    }

    private String html(ServiceOrderCompleted order) {
        return """
                <div style="font-family:Arial,sans-serif;color:#1f2937;max-width:520px">
                  <h2 style="margin:0 0 8px">Seu carro está pronto!</h2>
                  <p>Olá, <strong>%s</strong>.</p>
                  <p>O serviço no seu <strong>%s %s</strong> (placa %s) foi concluído.</p>
                  <p style="font-size:18px">Total: <strong>%s</strong></p>
                  <p>O recibo da %s está em anexo.</p>
                  <p style="color:#6b7280">%s</p>
                </div>
                """.formatted(
                escape(order.customer().name()),
                escape(order.vehicle().brand()),
                escape(order.vehicle().model()),
                escape(order.vehicle().plate()),
                ReceiptFormat.money(order.total()),
                ReceiptFormat.orderNumber(order.number()),
                escape(props.name()));
    }

    private static String escape(String text) {
        return text.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;").replace("\"", "&quot;");
    }
}
