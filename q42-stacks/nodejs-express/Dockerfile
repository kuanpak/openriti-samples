# syntax=docker/dockerfile:1
# A plain Dockerfile: it builds and runs the app, and nothing else. There is no
# tracing agent in it and no OpenTelemetry package among the dependencies, so
# that any trace this app produces was added by the platform at deploy time.
FROM node:22-slim
WORKDIR /app
COPY package.json ./
RUN npm install --omit=dev --no-audit --no-fund
COPY server.js ./
# The Stack's contract: the app listens on 8080. No tracing variable is set here.
ENV NODE_ENV=production
EXPOSE 8080
USER node
CMD ["node", "server.js"]
