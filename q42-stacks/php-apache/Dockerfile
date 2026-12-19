# syntax=docker/dockerfile:1
# A plain Dockerfile: it builds and runs the app, and nothing else. There is no
# tracing extension in it and no OpenTelemetry package in composer.json, so that
# any trace this app produces was added by the platform at deploy time.
# PHP 8.4 on Debian (glibc, not ZTS): the two defaults the tracing agent assumes,
# so only the version needs saying on the Component.
FROM composer:2 AS vendor
WORKDIR /app
COPY composer.json ./
RUN composer install --no-dev --no-interaction --no-progress --ignore-platform-reqs

FROM php:8.4-apache
# The Stack's contract: the app listens on 8080. The image listens on 80 and
# reads no variable for it, so its own config is changed, and the build fails if
# the change did not take. No tracing variable is set here.
RUN sed -ri 's/^Listen 80$/Listen 8080/' /etc/apache2/ports.conf \
 && sed -ri 's/:80>/:8080>/' /etc/apache2/sites-available/000-default.conf \
 && grep -q '^Listen 8080$' /etc/apache2/ports.conf \
 && grep -q ':8080>' /etc/apache2/sites-available/000-default.conf \
 && a2enmod rewrite >/dev/null
# The app sits where the image already serves from: the front controller and an
# .htaccess that sends every request to it, and vendor/ one level above.
ENV APACHE_DOCUMENT_ROOT=/var/www/app/public
RUN sed -ri 's#/var/www/html#${APACHE_DOCUMENT_ROOT}#g' /etc/apache2/sites-available/000-default.conf /etc/apache2/apache2.conf \
 && sed -ri 's/AllowOverride None/AllowOverride All/' /etc/apache2/apache2.conf
COPY --from=vendor /app /var/www/app
COPY public/ /var/www/app/public/
RUN printf '<IfModule mod_rewrite.c>\n  RewriteEngine On\n  RewriteCond %%{REQUEST_FILENAME} !-f\n  RewriteRule ^ index.php [QSA,L]\n</IfModule>\n' > /var/www/app/public/.htaccess
EXPOSE 8080
