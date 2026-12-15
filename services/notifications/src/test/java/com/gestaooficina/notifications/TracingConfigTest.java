package com.gestaooficina.notifications;

import static org.assertj.core.api.Assertions.assertThat;

import io.micrometer.observation.Observation;
import io.micrometer.observation.ObservationPredicate;
import org.junit.jupiter.api.Test;
import org.springframework.http.server.observation.ServerRequestObservationContext;
import org.springframework.mock.web.MockHttpServletRequest;
import org.springframework.mock.web.MockHttpServletResponse;

class TracingConfigTest {

    private final ObservationPredicate predicate = new TracingConfig().skipHealthChecks();

    @Test
    void ignores_health_checks() {
        assertThat(predicate.test("http.server.requests", request("/actuator/health/readiness"))).isFalse();
    }

    @Test
    void keeps_everything_else() {
        assertThat(predicate.test("http.server.requests", request("/receipts"))).isTrue();
        assertThat(predicate.test("spring.rabbit.listener", new Observation.Context())).isTrue();
    }

    private static ServerRequestObservationContext request(String path) {
        return new ServerRequestObservationContext(new MockHttpServletRequest("GET", path), new MockHttpServletResponse());
    }
}
