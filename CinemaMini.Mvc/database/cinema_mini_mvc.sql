CREATE DATABASE IF NOT EXISTS `cinema_mini_mvc`
CHARACTER SET utf8mb4
COLLATE utf8mb4_unicode_ci;

USE `cinema_mini_mvc`;

CREATE TABLE IF NOT EXISTS `app_state_store` (
    `id` TINYINT NOT NULL,
    `state_json` LONGTEXT NOT NULL,
    `updated_at` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (`id`)
) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `roles` (
    `id` TINYINT UNSIGNED NOT NULL,
    `role_name` VARCHAR(30) NOT NULL,
    `display_name` VARCHAR(50) NOT NULL,
    PRIMARY KEY (`id`),
    UNIQUE KEY `uk_roles_role_name` (`role_name`)
) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;

INSERT IGNORE INTO `roles` (`id`, `role_name`, `display_name`)
VALUES
    (1, 'Admin', 'Quan tri vien'),
    (2, 'Staff', 'Nhan vien');

CREATE TABLE IF NOT EXISTS `users` (
    `id` INT NOT NULL AUTO_INCREMENT,
    `role_id` TINYINT UNSIGNED NOT NULL,
    `full_name` VARCHAR(120) NOT NULL,
    `username` VARCHAR(50) NOT NULL,
    `password_hash` VARCHAR(255) NOT NULL,
    `is_active` BIT(1) NOT NULL DEFAULT b'1',
    `created_at_utc` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `updated_at_utc` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (`id`),
    UNIQUE KEY `uk_users_username` (`username`),
    KEY `ix_users_role_id` (`role_id`),
    CONSTRAINT `fk_users_roles` FOREIGN KEY (`role_id`) REFERENCES `roles` (`id`)
) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `movies` (
    `id` INT NOT NULL AUTO_INCREMENT,
    `title` VARCHAR(120) NOT NULL,
    `genre` VARCHAR(80) NOT NULL,
    `duration_minutes` INT NOT NULL,
    `description_html` TEXT NOT NULL,
    `poster_path` VARCHAR(255) NULL,
    `is_active` BIT(1) NOT NULL DEFAULT b'1',
    `created_at_utc` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `updated_at_utc` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (`id`),
    KEY `ix_movies_title` (`title`),
    KEY `ix_movies_is_active` (`is_active`)
) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `rooms` (
    `id` INT NOT NULL AUTO_INCREMENT,
    `name` VARCHAR(80) NOT NULL,
    `row_count` INT NOT NULL,
    `column_count` INT NOT NULL,
    `is_active` BIT(1) NOT NULL DEFAULT b'1',
    `created_at_utc` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `updated_at_utc` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (`id`),
    UNIQUE KEY `uk_rooms_name` (`name`)
) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `seats` (
    `id` INT NOT NULL AUTO_INCREMENT,
    `room_id` INT NOT NULL,
    `seat_code` VARCHAR(10) NOT NULL,
    `row_label` VARCHAR(5) NOT NULL,
    `seat_number` INT NOT NULL,
    `is_active` BIT(1) NOT NULL DEFAULT b'1',
    `is_maintenance` BIT(1) NOT NULL DEFAULT b'0',
    `created_at_utc` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `updated_at_utc` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (`id`),
    UNIQUE KEY `uk_seats_room_seat_code` (`room_id`, `seat_code`),
    UNIQUE KEY `uk_seats_room_position` (`room_id`, `row_label`, `seat_number`),
    KEY `ix_seats_room_id` (`room_id`),
    CONSTRAINT `fk_seats_rooms` FOREIGN KEY (`room_id`) REFERENCES `rooms` (`id`) ON DELETE CASCADE
) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `customers` (
    `id` INT NOT NULL AUTO_INCREMENT,
    `full_name` VARCHAR(120) NOT NULL,
    `phone_number` VARCHAR(20) NOT NULL,
    `email` VARCHAR(120) NULL,
    `created_at_utc` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `updated_at_utc` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (`id`),
    KEY `ix_customers_phone_number` (`phone_number`),
    KEY `ix_customers_email` (`email`)
) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `showtimes` (
    `id` INT NOT NULL AUTO_INCREMENT,
    `movie_id` INT NOT NULL,
    `room_id` INT NOT NULL,
    `start_at_utc` DATETIME NOT NULL,
    `base_price` DECIMAL(12,2) NOT NULL,
    `status` TINYINT UNSIGNED NOT NULL DEFAULT 1,
    `created_at_utc` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `updated_at_utc` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (`id`),
    KEY `ix_showtimes_movie_id` (`movie_id`),
    KEY `ix_showtimes_room_start` (`room_id`, `start_at_utc`),
    KEY `ix_showtimes_status` (`status`),
    CONSTRAINT `fk_showtimes_movies` FOREIGN KEY (`movie_id`) REFERENCES `movies` (`id`),
    CONSTRAINT `fk_showtimes_rooms` FOREIGN KEY (`room_id`) REFERENCES `rooms` (`id`)
) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `tickets` (
    `id` INT NOT NULL AUTO_INCREMENT,
    `ticket_code` VARCHAR(40) NOT NULL,
    `showtime_id` INT NOT NULL,
    `seat_id` INT NOT NULL,
    `customer_id` INT NOT NULL,
    `sold_by_user_id` INT NOT NULL,
    `payment_method` TINYINT UNSIGNED NOT NULL DEFAULT 1,
    `status` TINYINT UNSIGNED NOT NULL DEFAULT 1,
    `amount` DECIMAL(12,2) NOT NULL,
    `sold_at_utc` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `cancelled_at_utc` DATETIME NULL,
    `created_at_utc` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `updated_at_utc` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    `active_ticket_flag` TINYINT GENERATED ALWAYS AS (CASE WHEN `status` = 1 THEN 1 ELSE NULL END) STORED,
    PRIMARY KEY (`id`),
    UNIQUE KEY `uk_tickets_ticket_code` (`ticket_code`),
    UNIQUE KEY `uk_tickets_showtime_seat_active` (`showtime_id`, `seat_id`, `active_ticket_flag`),
    KEY `ix_tickets_customer_id` (`customer_id`),
    KEY `ix_tickets_sold_by_user_id` (`sold_by_user_id`),
    KEY `ix_tickets_sold_at_utc` (`sold_at_utc`),
    KEY `ix_tickets_status` (`status`),
    CONSTRAINT `fk_tickets_showtimes` FOREIGN KEY (`showtime_id`) REFERENCES `showtimes` (`id`),
    CONSTRAINT `fk_tickets_seats` FOREIGN KEY (`seat_id`) REFERENCES `seats` (`id`),
    CONSTRAINT `fk_tickets_customers` FOREIGN KEY (`customer_id`) REFERENCES `customers` (`id`),
    CONSTRAINT `fk_tickets_users` FOREIGN KEY (`sold_by_user_id`) REFERENCES `users` (`id`)
) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `activity_logs` (
    `id` INT NOT NULL AUTO_INCREMENT,
    `module_name` VARCHAR(80) NOT NULL,
    `action_name` VARCHAR(80) NOT NULL,
    `description` TEXT NOT NULL,
    `actor_user_id` INT NULL,
    `actor_name` VARCHAR(120) NOT NULL,
    `created_at_utc` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (`id`),
    KEY `ix_activity_logs_module_name` (`module_name`),
    KEY `ix_activity_logs_created_at_utc` (`created_at_utc`),
    KEY `ix_activity_logs_actor_user_id` (`actor_user_id`),
    CONSTRAINT `fk_activity_logs_users` FOREIGN KEY (`actor_user_id`) REFERENCES `users` (`id`) ON DELETE SET NULL
) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;

-- Reference values used by the current MVC application:
-- roles.id: 1 = Admin, 2 = Staff
-- showtimes.status: 1 = Upcoming, 2 = OnSale, 3 = Closed
-- tickets.payment_method: 1 = Cash, 2 = Transfer
-- tickets.status: 1 = Paid, 2 = Cancelled
--
-- app_state_store is kept for backward compatibility with the current runtime.
-- The relational tables above are the target schema for the next step of mapping
-- MVC services to real MySQL tables.
