package com.gestaooficina.notifications.receipt;

import com.gestaooficina.notifications.messaging.ServiceOrderCompleted;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.stereotype.Service;

@Service
public class ReceiptService {

    private static final Logger log = LoggerFactory.getLogger(ReceiptService.class);

    private final ReceiptPdf pdf;
    private final ReceiptMailer mailer;
    private final ReceiptFiles files;

    public ReceiptService(ReceiptPdf pdf, ReceiptMailer mailer, ReceiptFiles files) {
        this.pdf = pdf;
        this.mailer = mailer;
        this.files = files;
    }

    public Outcome handle(ServiceOrderCompleted order) {
        if (files.exists(order.number())) {
            log.info("Recibo da OS #{} já foi feito, ignorando mensagem repetida", order.number());
            return Outcome.ALREADY_DONE;
        }

        var document = pdf.render(order);
        var outcome = Outcome.SAVED_ONLY;
        if (order.customer().hasEmail()) {
            mailer.send(order, document);
            outcome = Outcome.EMAILED;
        } else {
            log.info("Cliente da OS #{} não tem e-mail, recibo só foi guardado", order.number());
        }

        var path = files.save(order.number(), document);
        log.info("Recibo da OS #{} pronto em {}", order.number(), path);
        return outcome;
    }

    public enum Outcome {
        EMAILED,
        SAVED_ONLY,
        ALREADY_DONE
    }
}
