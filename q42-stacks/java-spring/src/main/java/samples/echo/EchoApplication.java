package samples.echo;

import org.springframework.boot.SpringApplication;
import org.springframework.boot.autoconfigure.SpringBootApplication;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RestController;

import java.util.Map;

/** A Spring Boot app with no tracing code, for proving that the platform adds tracing. */
@SpringBootApplication
@RestController
public class EchoApplication {

    public static void main(String[] args) {
        SpringApplication.run(EchoApplication.class, args);
    }

    @GetMapping({"/", "/echo"})
    public Map<String, String> echo(jakarta.servlet.http.HttpServletRequest request) {
        return Map.of(
                "message", "hello from Spring Boot",
                "method", request.getMethod(),
                "path", request.getRequestURI(),
                "java", System.getProperty("java.version"));
    }
}
