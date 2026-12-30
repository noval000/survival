"""Database operations for one-time Island 39 gameplay admission tickets."""


def issue_game_ticket(db, ticket_digest, session_digest, owner, world_id):
    """Bind a digest to a currently valid session within the caller's transaction.

    Returns the account id on success and None when the session is no longer
    valid. The caller must commit before returning the plaintext ticket.
    """
    db.execute("DELETE FROM game_admission_tickets WHERE expires_at <= now()")
    row = db.execute(
        """SELECT account_id FROM sessions
           WHERE token_hash=%s AND account_id=%s AND expires_at>now()
           FOR SHARE""",
        (session_digest, owner),
    ).fetchone()
    if row is None:
        return None

    db.execute(
        """INSERT INTO game_admission_tickets
           (ticket_hash,account_id,session_hash,world_id,expires_at)
           VALUES (%s,%s,%s,%s,now() + interval '45 seconds')""",
        (ticket_digest, row[0], session_digest, world_id),
    )
    return row[0]


def consume_game_ticket(db, ticket_digest, world_id):
    """Atomically delete and return an unexpired ticket bound to a live session."""
    return db.execute(
        """DELETE FROM game_admission_tickets
           WHERE ticket_hash=%s AND world_id=%s AND expires_at>now()
             AND EXISTS (SELECT 1 FROM sessions s
                         WHERE s.token_hash=game_admission_tickets.session_hash
                           AND s.account_id=game_admission_tickets.account_id
                           AND s.expires_at>now())
           RETURNING account_id, world_id""",
        (ticket_digest, world_id),
    ).fetchone()
