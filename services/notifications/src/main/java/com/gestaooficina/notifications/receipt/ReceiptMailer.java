package com.gestaooficina.notifications.receipt;

import com.gestaooficina.notifications.messaging.ServiceOrderCompleted;

public interface ReceiptMailer {

    void send(ServiceOrderCompleted order, byte[] pdf);
}
