# syntax=docker/dockerfile:1
# A plain Dockerfile: it runs the app, and nothing else. There is no tracing
# extension in it, so that any trace this app produces was added by the platform
# at deploy time. PHP 8.4 on Debian (glibc, not ZTS): the two defaults the
# tracing agent assumes, so only the version needs saying on the Component.
FROM php:8.4-apache
# The Stack's contract: the app listens on 8080. The image listens on 80 and
# reads no variable for it, so its own config is changed, and the build fails if
# the change did not take. No tracing variable is set here.
RUN sed -ri 's/^Listen 80$/Listen 8080/' /etc/apache2/ports.conf \
 && sed -ri 's/:80>/:8080>/' /etc/apache2/sites-available/000-default.conf \
 && grep -q '^Listen 8080$' /etc/apache2/ports.conf \
 && grep -q ':8080>' /etc/apache2/sites-available/000-default.conf
COPY public/ /var/www/html/
EXPOSE 8080
USER www-data
