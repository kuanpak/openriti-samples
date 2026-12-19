# syntax=docker/dockerfile:1
# A plain Dockerfile: it builds and runs the app, and nothing else. There is no
# tracing agent in it and no OpenTelemetry gem in the Gemfile, so that any trace
# this app produces was added by the platform at deploy time.
FROM ruby:3.3-slim
WORKDIR /app
COPY Gemfile ./
RUN bundle install --jobs 4 --retry 3 --without development test
COPY app.rb config.ru ./
# The Stack's contract: the app listens on 8080. No tracing variable is set here.
EXPOSE 8080
USER nobody
CMD ["bundle", "exec", "rackup", "-o", "0.0.0.0", "-p", "8080"]
