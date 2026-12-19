# syntax=docker/dockerfile:1
# The stock Nginx image with one page added, and nothing else. There is no
# tracing module in it, so any trace it produces was added by the platform at
# deploy time. It is 1.23.1: the tracing agent supports 1.22.0, 1.23.0 and
# 1.23.1 at this operator version (its nginx.md), and nothing newer.
FROM nginx:1.23.1
# The Stack's contract: the app listens on 8080. The image listens on 80 and
# reads no variable for it, so its own config is changed, and the build fails if
# the change did not take. No tracing variable is set here.
RUN sed -i -E 's/listen\s+80;/listen       8080;/' /etc/nginx/conf.d/default.conf \
 && grep -q 'listen       8080;' /etc/nginx/conf.d/default.conf
COPY public/ /usr/share/nginx/html/
EXPOSE 8080
