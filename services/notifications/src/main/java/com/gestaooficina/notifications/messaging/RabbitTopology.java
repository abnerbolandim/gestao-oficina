package com.gestaooficina.notifications.messaging;

import com.gestaooficina.notifications.OficinaProperties;
import org.springframework.amqp.core.Binding;
import org.springframework.amqp.core.BindingBuilder;
import org.springframework.amqp.core.Queue;
import org.springframework.amqp.core.QueueBuilder;
import org.springframework.amqp.core.TopicExchange;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;

@Configuration
public class RabbitTopology {

    @Bean
    TopicExchange events(OficinaProperties props) {
        return new TopicExchange(props.exchange(), true, false);
    }

    @Bean
    Queue receipts(OficinaProperties props) {
        return QueueBuilder.durable(props.queue())
                .deadLetterExchange("")
                .deadLetterRoutingKey(props.deadLetterQueue())
                .build();
    }

    @Bean
    Queue receiptsDeadLetters(OficinaProperties props) {
        return QueueBuilder.durable(props.deadLetterQueue()).build();
    }

    @Bean
    Binding receiptsBinding(Queue receipts, TopicExchange events, OficinaProperties props) {
        return BindingBuilder.bind(receipts).to(events).with(props.routingKey());
    }
}
