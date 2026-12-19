# syntax=docker/dockerfile:1
# A plain Dockerfile: it builds and runs the app, and nothing else. There is no
# tracing agent in it and no OpenTelemetry dependency in the pom, so that any
# trace this app produces was added by the platform at deploy time.
FROM maven:3.9-eclipse-temurin-21 AS build
WORKDIR /build
COPY pom.xml ./
RUN mvn -q -B dependency:go-offline
COPY src ./src
RUN mvn -q -B package -DskipTests

FROM eclipse-temurin:21-jre
WORKDIR /app
COPY --from=build /build/target/spring-echo-1.0.0.jar app.jar
EXPOSE 8080
USER nobody
CMD ["java", "-jar", "app.jar"]
