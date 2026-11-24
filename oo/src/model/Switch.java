package model;

/** Ключ. */
public final class Switch extends Element {
    private boolean closed;
    public Switch(String id, boolean closed) { super(id); this.closed = closed; }
    public boolean isClosed() { return closed; }
    public void setClosed(boolean closed) { this.closed = closed; }
    @Override public boolean idealWire(boolean respectKey) { return !respectKey || closed; }
    @Override public boolean conductsCurrent() { return true; }
}
