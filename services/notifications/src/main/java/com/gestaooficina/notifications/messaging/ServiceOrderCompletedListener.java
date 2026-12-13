package com.gestaooficina.notifications.messaging;

import com.gestaooficina.notifications.receipt.ReceiptService;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.amqp.core.Message;
import org.springframework.amqp.rabbit.annotation.RabbitListener;
import org.springframework.stereotype.Component;
import tools.jackson.databind.DeserializationFeature;
import tools.jackson.databind.json.JsonMapper;

@Component
public class ServiceOrderCompletedListener {

    private static final Logger log = LoggerFactory.getLogger(ServiceOrderCompletedListener.class);

    static final JsonMapper JSON = JsonMapper.builder()
            .disable(DeserializationFeature.FAIL_ON_UNKNOWN_PROPERTIES)
            .build();

    private final ReceiptService receipts;

    public ServiceOrderCompletedListener(ReceiptService receipts) {
        this.receipts = receipts;
    }

    @RabbitListener(queues = "${oficina.queue}")
    public void onMessage(Message message) {
        var event = JSON.readValue(message.getBody(), ServiceOrderCompleted.class);
        log.info("OS #{} concluída recebida (mensagem {})", event.number(), message.getMessageProperties().getMessageId());
        receipts.handle(event);
    }
}
