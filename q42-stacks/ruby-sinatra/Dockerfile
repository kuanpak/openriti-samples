# syntax=docker/dockerfile:1
# A plain Dockerfile: it builds and runs the app, and nothing else. There is no
# tracing agent in it and no OpenTelemetry gem in the Gemfile, so that any trace
# this app produces was added by the platform at deploy time.
#
# Two stages because one of Sinatra's dependencies (nio4r, through puma) compiles
# a C extension: it is built where the compiler is, and the gems are copied into
# a slim image that has none.
FROM ruby:3.3-slim AS build
WORKDIR /build
COPY Gemfile ./
RUN apt-get update -qq && apt-get install -y -qq build-essential >/dev/null \
 && bundle install --jobs 4 --retry 3 --without development test \
 && rm -rf /var/lib/apt/lists/*

FROM ruby:3.3-slim
WORKDIR /app
COPY --from=build /usr/local/bundle /usr/local/bundle
COPY Gemfile app.rb config.ru ./
COPY --from=build /build/Gemfile.lock ./
# The Stack's contract: the app listens on 8080. No tracing variable is set here.
EXPOSE 8080
USER nobody
CMD ["bundle", "exec", "rackup", "-o", "0.0.0.0", "-p", "8080"]
