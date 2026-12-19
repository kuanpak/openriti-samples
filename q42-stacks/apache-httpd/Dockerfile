# syntax=docker/dockerfile:1
# The stock Apache image with one page added, and nothing else. There is no
# tracing module in it, so any trace it produces was added by the platform at
# deploy time. The image has the layout the agent expects (/usr/local/apache2/conf).
FROM httpd:2.4
# The Stack's contract: the app listens on 8080. The image listens on 80 and
# reads no variable for it, so its own config is changed, and the build fails if
# the change did not take. No tracing variable is set here.
RUN sed -ri 's/^Listen 80$/Listen 8080/' /usr/local/apache2/conf/httpd.conf \
 && grep -q '^Listen 8080$' /usr/local/apache2/conf/httpd.conf
COPY public/ /usr/local/apache2/htdocs/
EXPOSE 8080
